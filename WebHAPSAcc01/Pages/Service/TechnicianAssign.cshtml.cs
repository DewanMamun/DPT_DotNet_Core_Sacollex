using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Service;

public class TechnicianAssignModel : PageModel
{
    private readonly IConfiguration _configuration;

    public TechnicianAssignModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public List<OpenJobItem> OpenJobs { get; set; } = new();
    public List<TechnicianItem> Technicians { get; set; } = new();
    public List<UserMobileModel> UserMobileList { get; set; } = new();

    [BindProperty]
    public AssignRequest Input { get; set; } = new();

    public string? StatusMessage { get; set; }
    public bool IsError { get; set; }

    public async Task OnGetAsync()
    {
        await LoadDropdownDataAsync();
    }

    // AJAX endpoint: returns JobCard details when JobNo changes
    // GET: ?handler=JobInfo&jobNo=12345
    public async Task<IActionResult> OnGetJobInfoAsync(string jobNo)
    {
        if (string.IsNullOrWhiteSpace(jobNo))
            return new JsonResult(new
            {
                customerName = "",
                customerMobile = "",
                technicianID = "",
                technicianName = "",
                agentMobile = ""
            });

        const string sql = @"
        SELECT TOP (1)
            CustomerName,
            CustomerMobile,
            TechnicianID,
            TechnicianName,
            AgentMobile
        FROM dbo.JobCard
        WHERE JobStatus = 'Open' AND JobNo = @JobNo";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNo.Trim();

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return NotFound();

        var customerName = GetStringSafe(reader, 0);
        var customerMobile = GetStringSafe(reader, 1);
        var techId = GetStringSafe(reader, 2);
        var techName = GetStringSafe(reader, 3);
        var agentMobile = GetStringSafe(reader, 4);

        // Optional fallback: if TechnicianName is blank in JobCard, look it up from TBLCOM110070300
        if (string.IsNullOrWhiteSpace(techName) && !string.IsNullOrWhiteSpace(techId))
        {
            techName = await GetTechnicianNameByIdAsync(techId);
        }

        return new JsonResult(new
        {
            customerName,
            customerMobile,
            technicianID = techId,
            technicianName = techName,
            agentMobile
        });
    }

    private async Task<string> GetTechnicianNameByIdAsync(string technicianId)
    {
        const string sql = @"
        SELECT TOP (1) UserName
        FROM dbo.TBLCOM110070300
        WHERE CAST(UserID AS nvarchar(50)) = @UserID";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserID", SqlDbType.NVarChar, 50).Value = technicianId;

        await conn.OpenAsync();
        var result = await cmd.ExecuteScalarAsync();
        return result == null || result == DBNull.Value ? "" : result.ToString() ?? "";
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.JobNo) ||
            string.IsNullOrWhiteSpace(Input.NewTechID) ||
            string.IsNullOrWhiteSpace(Input.AgentMobile))
        {
            StatusMessage = "JobNo, New Technician, and Agent Mobile are required.";
            IsError = true;
            await LoadDropdownDataAsync();
            return Page();
        }

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            // 1. Read current technician snapshot from JobCard
            string? currentTechId = null;
            string? currentTechName = null;

            const string selectCurrentSql = @"
                SELECT TOP (1) TechnicianID, TechnicianName
                FROM dbo.JobCard
                WHERE JobNo = @JobNo AND JobStatus = 'Open'";

            await using (var selectCmd = new SqlCommand(selectCurrentSql, conn, tx))
            {
                selectCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = Input.JobNo;
                await using var reader = await selectCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await tx.RollbackAsync();
                    StatusMessage = $"Open job '{Input.JobNo}' was not found.";
                    IsError = true;
                    await LoadDropdownDataAsync();
                    return Page();
                }

                currentTechId = reader.IsDBNull(0) ? null : reader.GetString(0);
                currentTechName = reader.IsDBNull(1) ? null : reader.GetString(1);
            }

            // 2. Lookup NewTechName from TBLCOM110070300 (avoids trusting client text)
            string? newTechName = null;
            const string techSql = @"
                SELECT TOP (1) UserName
                FROM dbo.TBLCOM110070300
                WHERE UserGroup = N'Service' AND UserID = @UserID";

            await using (var techCmd = new SqlCommand(techSql, conn, tx))
            {
                techCmd.Parameters.Add("@UserID", SqlDbType.NVarChar, 50).Value = Input.NewTechID;
                var result = await techCmd.ExecuteScalarAsync();
                newTechName = result == null || result == DBNull.Value ? null : result.ToString();
            }

            // 3. Update dbo.JobCard
            const string updateJobSql = @"
                UPDATE dbo.JobCard
                SET TechnicianID = @NewTechID,
                    TechnicianName = @NewTechName,
                    AgentMobile = @AgentMobile
                WHERE JobNo = @JobNo AND JobStatus = 'Open'";

            await using (var updateCmd = new SqlCommand(updateJobSql, conn, tx))
            {
                updateCmd.Parameters.Add("@NewTechID", SqlDbType.NVarChar, 50).Value = Input.NewTechID;
                updateCmd.Parameters.Add("@NewTechName", SqlDbType.NVarChar, 100).Value = (object?)newTechName ?? DBNull.Value;
                updateCmd.Parameters.Add("@AgentMobile", SqlDbType.NVarChar, 50).Value = Input.AgentMobile;
                updateCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = Input.JobNo;
                await updateCmd.ExecuteNonQueryAsync();
            }

            // 4. Insert audit row into dbo.JobCardTechnicianLog
            const string insertLogSql = @"
                INSERT INTO dbo.JobCardTechnicianLog
                    (JobNo, CurrentTecID, CurrentTechName, NewTechID, NewTechName, AgentMobile)
                VALUES
                    (@JobNo, @CurrentTecID, @CurrentTechName, @NewTechID, @NewTechName, @AgentMobile)";

            await using (var logCmd = new SqlCommand(insertLogSql, conn, tx))
            {
                logCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = Input.JobNo;
                logCmd.Parameters.Add("@CurrentTecID", SqlDbType.NVarChar, 50).Value = (object?)currentTechId ?? DBNull.Value;
                logCmd.Parameters.Add("@CurrentTechName", SqlDbType.NVarChar, 50).Value = (object?)currentTechName ?? DBNull.Value;
                logCmd.Parameters.Add("@NewTechID", SqlDbType.NVarChar, 50).Value = Input.NewTechID;
                logCmd.Parameters.Add("@NewTechName", SqlDbType.NVarChar, 50).Value = (object?)newTechName ?? DBNull.Value;
                logCmd.Parameters.Add("@AgentMobile", SqlDbType.NVarChar, 50).Value = Input.AgentMobile;
                await logCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            StatusMessage = $"Technician updated for Job #{Input.JobNo} and logged.";
            IsError = false;
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            StatusMessage = $"Failed to assign technician: {ex.Message}";
            IsError = true;
        }

        await LoadDropdownDataAsync();
        return Page();
    }

    private async Task LoadDropdownDataAsync()
    {
        OpenJobs = await LoadOpenJobsAsync();
        Technicians = await LoadTechniciansAsync();
        UserMobileList = await LoadUserMobilesAsync();
    }

    private async Task<List<OpenJobItem>> LoadOpenJobsAsync()
    {
        var list = new List<OpenJobItem>();
        const string sql = @"
            SELECT JobNo, CustomerName, CustomerMobile, TechnicianID, TechnicianName, AgentMobile
            FROM dbo.JobCard
            WHERE JobStatus = 'Open'
            ORDER BY JobNo DESC";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(new OpenJobItem
            {
                JobNo = reader.IsDBNull(0) ? "" : reader.GetString(0),
                CustomerName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                CustomerMobile = reader.IsDBNull(2) ? "" : reader.GetString(2),
                TechnicianID = reader.IsDBNull(3) ? "" : reader.GetString(3),
                TechnicianName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                AgentMobile = reader.IsDBNull(5) ? "" : reader.GetString(5)
            });
        }

        return list;
    }

    private async Task<List<TechnicianItem>> LoadTechniciansAsync()
    {
        var list = new List<TechnicianItem>();
        const string sql = @"
        SELECT CAST(UserID AS nvarchar(50)) AS UserID,
               CAST(UserName AS nvarchar(100)) AS Technician
        FROM dbo.TBLCOM110070300
        WHERE UserGroup = N'Service'
        ORDER BY Technician";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(new TechnicianItem
            {
                UserID = GetStringSafe(reader, 0),
                Technician = GetStringSafe(reader, 1)
            });
        }

        return list;
    }

    private static string GetStringSafe(SqlDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal))
            return string.Empty;

        var value = reader.GetValue(ordinal);
        return value as string
               ?? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
               ?? string.Empty;
    }

    private async Task<List<UserMobileModel>> LoadUserMobilesAsync()
    {
        var userMobiles = new List<UserMobileModel>();
        var username = HttpContext.Session.GetString("Username");
        if (string.IsNullOrWhiteSpace(username))
            return userMobiles;

        const string query = @"
            SELECT UserName, UserMobile
            FROM dbo.TBLCOM110070300
            WHERE UserName = @UserName";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(query, conn);
        cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 100).Value = username;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            userMobiles.Add(new UserMobileModel
            {
                UserMobile = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
            });
        }

        return userMobiles;
    }

    private SqlConnection CreateConnection()
    {
        var cs = _configuration.GetConnectionString("MyConnectionSting")
                 ?? throw new InvalidOperationException("Missing MyConnectionSting.");
        return new SqlConnection(cs);
    }



    public class AssignRequest
    {
        public string JobNo { get; set; } = string.Empty;
        public string NewTechID { get; set; } = string.Empty;
        public string AgentMobile { get; set; } = string.Empty;
    }

    public class OpenJobItem
    {
        public string JobNo { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerMobile { get; set; } = string.Empty;
        public string TechnicianID { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public string AgentMobile { get; set; } = string.Empty;
    }

    public class TechnicianItem
    {
        public string UserID { get; set; } = string.Empty;
        public string Technician { get; set; } = string.Empty;
    }

    public class UserMobileModel
    {
        public string UserMobile { get; set; } = string.Empty;
    }



}