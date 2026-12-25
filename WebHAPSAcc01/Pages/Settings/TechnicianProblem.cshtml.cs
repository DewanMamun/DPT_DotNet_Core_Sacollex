using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class TechnicianProblemModel : PageModel
    {
        private readonly IConfiguration _config;

        public TechnicianProblemModel(IConfiguration config)
        {
            _config = config;
        }

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        private string GetConnectionString() =>
            _config.GetConnectionString("MyConnectionSting")
            ?? throw new InvalidOperationException("Connection string 'MyConnectionSting' is missing.");

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<TechnicianProblemDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT TechnicianProblemID, TechnicianProblemName
                    FROM [dbo].[JobCardTechnicianProblem]
                    ORDER BY TechnicianProblemID";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new TechnicianProblemDto
                    {
                        TechnicianProblemID = reader["TechnicianProblemID"]?.ToString(),
                        TechnicianProblemName = reader["TechnicianProblemName"]?.ToString()
                    });
                }

                return new JsonResult(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error loading data: " + ex.Message);
            }
        }

        // CREATE & UPDATE: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<TechnicianProblemDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];
            var problemId = item.TechnicianProblemID?.Trim();
            var problemName = item.TechnicianProblemName?.Trim();
            var originalId = item.OriginalTechnicianProblemID?.Trim();

            if (string.IsNullOrWhiteSpace(problemId) || string.IsNullOrWhiteSpace(problemName))
            {
                return BadRequest("Technician Problem ID and Technician Problem Name are required.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (!string.IsNullOrWhiteSpace(originalId))
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardTechnicianProblem]
                        SET TechnicianProblemName = @TechnicianProblemName
                        WHERE TechnicianProblemID = @OriginalTechnicianProblemID";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@TechnicianProblemName", problemName);
                    cmd.Parameters.AddWithValue("@OriginalTechnicianProblemID", originalId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return NotFound("Record not found for update.");
                    }

                    return new JsonResult(new { success = true, message = "Technician Problem updated successfully!" });
                }

                // INSERT MODE
                const string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardTechnicianProblem] WHERE TechnicianProblemID = @TechnicianProblemID";
                await using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@TechnicianProblemID", problemId);
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Technician Problem ID '{problemId}' already exists.");
                    }
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardTechnicianProblem] (TechnicianProblemID, TechnicianProblemName)
                    VALUES (@TechnicianProblemID, @TechnicianProblemName)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@TechnicianProblemID", problemId);
                    cmd.Parameters.AddWithValue("@TechnicianProblemName", problemName);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Technician Problem saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] TechnicianProblemDto? model)
        {
            var problemId = model?.TechnicianProblemID?.Trim();
            if (string.IsNullOrWhiteSpace(problemId))
            {
                return BadRequest("Invalid Technician Problem ID.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardTechnicianProblem] WHERE TechnicianProblemID = @TechnicianProblemID";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@TechnicianProblemID", problemId);

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound("Technician Problem record not found.");
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class TechnicianProblemDto
        {
            public string? OriginalTechnicianProblemID { get; set; }
            public string? TechnicianProblemID { get; set; }
            public string? TechnicianProblemName { get; set; }
        }
    }
}