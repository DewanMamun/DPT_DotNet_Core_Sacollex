using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class ComplainTypeModel : PageModel
    {
        private static readonly HashSet<string> AllowedGroups = new(StringComparer.OrdinalIgnoreCase)
        {
            "Battery",
            "IPS"
        };

        private readonly IConfiguration _config;

        public ComplainTypeModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        // GET: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var complaintypes = new List<ComplainTypeItem>();

            const string query = @"
                SELECT TOP (100) PERCENT
                    ComplainTypeCode,
                    ComplainTypeName,
                    ComplainTypeGroup,
                    ComplainTypeDescription,
                    Priority,
                    IsActive
                FROM dbo.JobCardComplainType
                ORDER BY ComplainTypeGroup, ComplainTypeCode";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                complaintypes.Add(new ComplainTypeItem
                {
                    ComplainTypeCode = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ComplainTypeName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    ComplainTypeGroup = reader.IsDBNull(2) ? "Battery" : reader.GetString(2),
                    ComplainTypeDescription = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    Priority = reader.IsDBNull(4) ? "Medium" : reader.GetString(4),
                    IsActive = !reader.IsDBNull(5) && reader.GetBoolean(5)
                });
            }

            return new JsonResult(complaintypes);
        }

        // POST: ?handler=SaveData (Handles both Insert & Update)
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<ComplainTypeItem>? items)
        {
            if (items == null || items.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = items[0];

            if (string.IsNullOrWhiteSpace(item.ComplainTypeCode) || string.IsNullOrWhiteSpace(item.ComplainTypeName))
            {
                return BadRequest("Complain Code and Complain Type Name are required.");
            }

            var group = NormalizeGroup(item.ComplainTypeGroup);
            if (group is null)
            {
                return BadRequest("Complain Type Group must be either 'Battery' or 'IPS'.");
            }

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            // UPDATE when OriginalCode is provided; otherwise INSERT
            if (!string.IsNullOrWhiteSpace(item.OriginalCode))
            {
                const string updateQuery = @"
                    UPDATE dbo.JobCardComplainType
                    SET ComplainTypeCode = @Code,
                        ComplainTypeName = @Name,
                        ComplainTypeGroup = @Group,
                        ComplainTypeDescription = @Description,
                        Priority = @Priority,
                        IsActive = @IsActive
                    WHERE ComplainTypeCode = @OriginalCode";

                await using var cmd = new SqlCommand(updateQuery, conn);
                cmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());
                cmd.Parameters.AddWithValue("@Name", item.ComplainTypeName.Trim());
                cmd.Parameters.AddWithValue("@Group", group);
                cmd.Parameters.AddWithValue("@Description", (object?)item.ComplainTypeDescription?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Priority", item.Priority ?? "Medium");
                cmd.Parameters.AddWithValue("@IsActive", item.IsActive);
                cmd.Parameters.AddWithValue("@OriginalCode", item.OriginalCode.Trim());

                await cmd.ExecuteNonQueryAsync();
                return new JsonResult(new { success = true, message = "Data updated successfully!" });
            }
            else
            {
                const string checkQuery = "SELECT COUNT(1) FROM dbo.JobCardComplainType WHERE ComplainTypeCode = @Code";
                await using (var checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Complain Code '{item.ComplainTypeCode}' already exists.");
                    }
                }

                const string insertQuery = @"
                    INSERT INTO dbo.JobCardComplainType
                        (ComplainTypeCode, ComplainTypeName, ComplainTypeGroup, ComplainTypeDescription, Priority, IsActive)
                    VALUES
                        (@Code, @Name, @Group, @Description, @Priority, @IsActive)";

                await using var cmd = new SqlCommand(insertQuery, conn);
                cmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());
                cmd.Parameters.AddWithValue("@Name", item.ComplainTypeName.Trim());
                cmd.Parameters.AddWithValue("@Group", group);
                cmd.Parameters.AddWithValue("@Description", (object?)item.ComplainTypeDescription?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Priority", item.Priority ?? "Medium");
                cmd.Parameters.AddWithValue("@IsActive", item.IsActive);

                await cmd.ExecuteNonQueryAsync();
                return new JsonResult(new { success = true, message = "Data saved successfully!" });
            }
        }

        // POST: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] ComplainTypeItem? item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ComplainTypeCode))
            {
                return BadRequest("Invalid Complain Type Code.");
            }

            const string deleteQuery = @"
                DELETE FROM dbo.JobCardComplainType
                WHERE ComplainTypeCode = @Code";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(deleteQuery, conn);
            cmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();

            return new JsonResult(new { success = true, message = "Deleted successfully!" });
        }

        private static string? NormalizeGroup(string? group)
        {
            if (string.IsNullOrWhiteSpace(group))
                return null;

            var trimmed = group.Trim();
            if (!AllowedGroups.Contains(trimmed))
                return null;

            return string.Equals(trimmed, "IPS", StringComparison.OrdinalIgnoreCase) ? "IPS" : "Battery";
        }

        public class ComplainTypeItem
        {
            public string? OriginalCode { get; set; }
            public string ComplainTypeCode { get; set; } = string.Empty;
            public string ComplainTypeName { get; set; } = string.Empty;
            public string ComplainTypeGroup { get; set; } = "Battery";
            public string Priority { get; set; } = "Medium";
            public string? ComplainTypeDescription { get; set; }
            public bool IsActive { get; set; } = true;
        }
    }
}