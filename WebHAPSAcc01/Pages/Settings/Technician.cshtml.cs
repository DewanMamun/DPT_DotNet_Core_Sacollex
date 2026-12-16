using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class TechnicianModel : PageModel
    {
        private readonly IConfiguration _config;

        public TechnicianModel(IConfiguration config)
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
            var technicians = new List<TechnicianItem>();

            const string query = @"
                SELECT TOP (100) PERCENT TechnicianID, TechnicianName
                FROM dbo.JobCardTechnician
                ORDER BY TechnicianID";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicians.Add(new TechnicianItem
                {
                    TechnicianID = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    TechnicianName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return new JsonResult(technicians);
        }

        // POST: ?handler=SaveData (Handles both Insert & Update)
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<TechnicianItem>? items)
        {
            if (items == null || items.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = items[0];

            if (string.IsNullOrWhiteSpace(item.TechnicianID) || string.IsNullOrWhiteSpace(item.TechnicianName))
            {
                return BadRequest("Technician ID and Technician Name are required.");
            }

            if (item.TechnicianID.Trim().Length > 50 || item.TechnicianName.Trim().Length > 50)
            {
                return BadRequest("Technician ID and Technician Name cannot exceed 50 characters.");
            }

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            if (!string.IsNullOrWhiteSpace(item.OriginalTechnicianID))
            {
                const string updateQuery = @"
                    UPDATE dbo.JobCardTechnician
                    SET TechnicianName = @TechnicianName
                    WHERE TechnicianID = @OriginalTechnicianID";

                await using var cmd = new SqlCommand(updateQuery, conn);
                cmd.Parameters.AddWithValue("@TechnicianName", item.TechnicianName.Trim());
                cmd.Parameters.AddWithValue("@OriginalTechnicianID", item.OriginalTechnicianID.Trim());

                await cmd.ExecuteNonQueryAsync();
                return new JsonResult(new { success = true, message = "Technician updated successfully!" });
            }
            else
            {
                const string checkQuery = "SELECT COUNT(1) FROM dbo.JobCardTechnician WHERE TechnicianID = @TechnicianID";
                await using (var checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@TechnicianID", item.TechnicianID.Trim());
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Technician ID '{item.TechnicianID}' already exists.");
                    }
                }

                const string insertQuery = @"
                    INSERT INTO dbo.JobCardTechnician (TechnicianID, TechnicianName)
                    VALUES (@TechnicianID, @TechnicianName)";

                await using var cmd = new SqlCommand(insertQuery, conn);
                cmd.Parameters.AddWithValue("@TechnicianID", item.TechnicianID.Trim());
                cmd.Parameters.AddWithValue("@TechnicianName", item.TechnicianName.Trim());

                await cmd.ExecuteNonQueryAsync();
                return new JsonResult(new { success = true, message = "Technician saved successfully!" });
            }
        }

        // POST: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] TechnicianItem? item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.TechnicianID))
            {
                return BadRequest("Invalid Technician ID.");
            }

            var technicianId = item.TechnicianID.Trim();

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            // 1. Check if TechnicianID is referenced in dbo.JobCard
            const string checkQuery = @"
                        SELECT TOP (1) 1
                        FROM dbo.JobCard
                        WHERE TechnicianID = @TechnicianID";

            await using (var checkCmd = new SqlCommand(checkQuery, conn))
            {
                checkCmd.Parameters.AddWithValue("@TechnicianID", technicianId);
                var exists = await checkCmd.ExecuteScalarAsync();

                if (exists != null && exists != DBNull.Value)
                {
                    return BadRequest($"Cannot delete Technician ID '{technicianId}' as it is referenced in JobCard.");
                }
            }

            // 2. Delete if not referenced
            const string deleteQuery = @"
                        DELETE FROM dbo.JobCardTechnician
                        WHERE TechnicianID = @TechnicianID";

            await using (var deleteCmd = new SqlCommand(deleteQuery, conn))
            {
                deleteCmd.Parameters.AddWithValue("@TechnicianID", technicianId);
                await deleteCmd.ExecuteNonQueryAsync();
            }

            return new JsonResult(new { success = true, message = "Technician deleted successfully!" });
        }


        public class TechnicianItem
        {
            public string? OriginalTechnicianID { get; set; }
            public string TechnicianID { get; set; } = string.Empty;
            public string TechnicianName { get; set; } = string.Empty;
        }


    }
}