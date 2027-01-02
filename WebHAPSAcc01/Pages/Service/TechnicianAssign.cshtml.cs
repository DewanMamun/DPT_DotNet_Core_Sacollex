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
    public List<JobCardRef> JobNoList { get; set; } = new();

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

    // AJAX JSON endpoint called by StoreData2DB()
    // POST: ?handler=SaveAssignment
    public async Task<IActionResult> OnPostSaveAssignmentAsync([FromBody] AssignRequest? input)
    {
        input ??= Input;

        var jobNo = input.JobNo?.Trim();
        var newTechId = input.NewTechID?.Trim();
        var agentMobile = input.AgentMobile?.Trim();

        if (string.IsNullOrWhiteSpace(jobNo) ||
            string.IsNullOrWhiteSpace(newTechId) ||
            string.IsNullOrWhiteSpace(agentMobile))
        {
            return new JsonResult(new
            {
                success = false,
                message = "JobNo, New Technician, and Agent Mobile are required."
            })
            { StatusCode = StatusCodes.Status400BadRequest };
        }

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            string? currentTechId = null;
            string? currentTechName = null;

            const string selectCurrentSql = @"
            SELECT TOP (1) TechnicianID, TechnicianName
            FROM dbo.JobCard
            WHERE JobNo = @JobNo AND JobStatus = 'Open'";

            await using (var selectCmd = new SqlCommand(selectCurrentSql, conn, tx))
            {
                selectCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNo;
                await using var reader = await selectCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await tx.RollbackAsync();
                    return new JsonResult(new
                    {
                        success = false,
                        message = $"Open job '{jobNo}' was not found."
                    })
                    { StatusCode = StatusCodes.Status404NotFound };
                }

                currentTechId = reader.IsDBNull(0) ? null : reader.GetString(0);
                currentTechName = reader.IsDBNull(1) ? null : reader.GetString(1);
            }

            if (!string.IsNullOrWhiteSpace(currentTechId) &&
                string.Equals(currentTechId.Trim(), newTechId, StringComparison.OrdinalIgnoreCase))
            {
                await tx.RollbackAsync();
                return new JsonResult(new
                {
                    success = false,
                    message = "Current Technician and Assign Technician cannot be the same."
                })
                { StatusCode = StatusCodes.Status400BadRequest };
            }

            string? newTechName = null;
            const string techSql = @"
            SELECT TOP (1) UserName
            FROM dbo.TBLCOM110070300
            WHERE UserGroup = N'Service' AND UserID = @UserID";

            await using (var techCmd = new SqlCommand(techSql, conn, tx))
            {
                techCmd.Parameters.Add("@UserID", SqlDbType.NVarChar, 50).Value = newTechId;
                var result = await techCmd.ExecuteScalarAsync();
                newTechName = result == null || result == DBNull.Value ? null : result.ToString();
            }

            const string updateJobSql = @"
            UPDATE dbo.JobCard
            SET TechnicianID = @NewTechID,
                TechnicianName = @NewTechName,
                AgentMobile = @AgentMobile
            WHERE JobNo = @JobNo AND JobStatus = 'Open'";

            await using (var updateCmd = new SqlCommand(updateJobSql, conn, tx))
            {
                updateCmd.Parameters.Add("@NewTechID", SqlDbType.NVarChar, 50).Value = newTechId;
                updateCmd.Parameters.Add("@NewTechName", SqlDbType.NVarChar, 100).Value = (object?)newTechName ?? DBNull.Value;
                updateCmd.Parameters.Add("@AgentMobile", SqlDbType.NVarChar, 50).Value = agentMobile;
                updateCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNo;
                await updateCmd.ExecuteNonQueryAsync();
            }

            const string insertLogSql = @"
            INSERT INTO dbo.JobCardTechnicianLog
                (JobNo, CurrentTecID, CurrentTechName, NewTechID, NewTechName, AgentMobile)
            VALUES
                (@JobNo, @CurrentTecID, @CurrentTechName, @NewTechID, @NewTechName, @AgentMobile)";

            await using (var logCmd = new SqlCommand(insertLogSql, conn, tx))
            {
                logCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNo;
                logCmd.Parameters.Add("@CurrentTecID", SqlDbType.NVarChar, 50).Value = (object?)currentTechId?.Trim() ?? DBNull.Value;
                logCmd.Parameters.Add("@CurrentTechName", SqlDbType.NVarChar, 100).Value = (object?)currentTechName ?? DBNull.Value;
                logCmd.Parameters.Add("@NewTechID", SqlDbType.NVarChar, 50).Value = newTechId;
                logCmd.Parameters.Add("@NewTechName", SqlDbType.NVarChar, 100).Value = (object?)newTechName ?? DBNull.Value;
                logCmd.Parameters.Add("@AgentMobile", SqlDbType.NVarChar, 50).Value = agentMobile;
                await logCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                message = $"Success: Technician updated for Job #{jobNo} and logged."
            });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new JsonResult(new
            {
                success = false,
                message = $"Failed to assign technician: {ex.Message}"
            })
            { StatusCode = StatusCodes.Status500InternalServerError };
        }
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

    private async Task LoadDropdownDataAsync()
    {
        OpenJobs = await LoadOpenJobsAsync();
        Technicians = await LoadTechniciansAsync();
        UserMobileList = await LoadUserMobilesAsync();
        JobNoList = await LoadJobNoListAsync();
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

    public async Task<List<JobCardRef>> LoadJobNoListAsync()
    {
        var jobCards = new List<JobCardRef>();

        const string query = @"
            SELECT TOP (100) PERCENT JobNo
            FROM dbo.JobCard
            WHERE (JobStatus = 'Open')
            ORDER BY JobNo";

        await using var conn = CreateConnection();
        await using var cmd = new SqlCommand(query, conn);

        await conn.OpenAsync();
        await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            jobCards.Add(new JobCardRef
            {
                JobNo = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
            });
        }

        return jobCards;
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

    public class JobCardRef
    {
        public string JobNo { get; set; } = string.Empty;
    }




}