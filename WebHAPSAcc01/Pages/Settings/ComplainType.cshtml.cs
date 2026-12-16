using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class ComplainTypeModel : PageModel
    {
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
                SELECT TOP (100) PERCENT ComplainTypeCode, ComplainTypeName, ComplainTypeDescription, Priority, IsActive
                FROM dbo.JobCardComplainType
                ORDER BY ComplainTypeCode";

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
                    ComplainTypeDescription = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    Priority = reader.IsDBNull(3) ? "Medium" : reader.GetString(3),
                    IsActive = !reader.IsDBNull(4) && reader.GetBoolean(4)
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

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            // If OriginalCode has a value, perform UPDATE; otherwise, perform INSERT
            if (!string.IsNullOrWhiteSpace(item.OriginalCode))
            {
                const string updateQuery = @"
                    UPDATE dbo.JobCardComplainType
                    SET ComplainTypeCode = @Code,
                        ComplainTypeName = @Name,
                        ComplainTypeDescription = @Description,
                        Priority = @Priority,
                        IsActive = @IsActive
                    WHERE ComplainTypeCode = @OriginalCode";

                await using var cmd = new SqlCommand(updateQuery, conn);
                cmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());
                cmd.Parameters.AddWithValue("@Name", item.ComplainTypeName.Trim());
                cmd.Parameters.AddWithValue("@Description", (object?)item.ComplainTypeDescription?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Priority", item.Priority ?? "Medium");
                cmd.Parameters.AddWithValue("@IsActive", item.IsActive);
                cmd.Parameters.AddWithValue("@OriginalCode", item.OriginalCode.Trim());

                await cmd.ExecuteNonQueryAsync();
                return new JsonResult(new { success = true, message = "Data updated successfully!" });
            }
            else
            {
                // Check duplicate code before insert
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
                        (ComplainTypeCode, ComplainTypeName, ComplainTypeDescription, Priority, IsActive)
                    VALUES
                        (@Code, @Name, @Description, @Priority, @IsActive)";

                await using var cmd = new SqlCommand(insertQuery, conn);
                cmd.Parameters.AddWithValue("@Code", item.ComplainTypeCode.Trim());
                cmd.Parameters.AddWithValue("@Name", item.ComplainTypeName.Trim());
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

        public class ComplainTypeItem
        {
            public string? OriginalCode { get; set; }
            public string ComplainTypeCode { get; set; } = string.Empty;
            public string ComplainTypeName { get; set; } = string.Empty;
            public string Priority { get; set; } = "Medium";
            public string? ComplainTypeDescription { get; set; }
            public bool IsActive { get; set; } = true;
        }








    }
}