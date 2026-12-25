using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class TechnicianSolutionModel : PageModel
    {
        private readonly IConfiguration _config;

        public TechnicianSolutionModel(IConfiguration config)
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
            var list = new List<TechnicianSolutionDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT TechnicianSolutionID, TechnicianSolutionName
                    FROM [dbo].[JobCardTechnicianSolution]
                    ORDER BY TechnicianSolutionID";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new TechnicianSolutionDto
                    {
                        TechnicianSolutionID = reader["TechnicianSolutionID"]?.ToString(),
                        TechnicianSolutionName = reader["TechnicianSolutionName"]?.ToString()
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<TechnicianSolutionDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];
            var solutionId = item.TechnicianSolutionID?.Trim();
            var solutionName = item.TechnicianSolutionName?.Trim();
            var originalId = item.OriginalTechnicianSolutionID?.Trim();

            if (string.IsNullOrWhiteSpace(solutionId) || string.IsNullOrWhiteSpace(solutionName))
            {
                return BadRequest("Technician Solution ID and Technician Solution Name are required.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (!string.IsNullOrWhiteSpace(originalId))
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardTechnicianSolution]
                        SET TechnicianSolutionName = @TechnicianSolutionName
                        WHERE TechnicianSolutionID = @OriginalTechnicianSolutionID";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@TechnicianSolutionName", solutionName);
                    cmd.Parameters.AddWithValue("@OriginalTechnicianSolutionID", originalId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return NotFound("Record not found for update.");
                    }

                    return new JsonResult(new { success = true, message = "Technician Solution updated successfully!" });
                }

                // INSERT MODE
                const string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardTechnicianSolution] WHERE TechnicianSolutionID = @TechnicianSolutionID";
                await using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@TechnicianSolutionID", solutionId);
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Technician Solution ID '{solutionId}' already exists.");
                    }
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardTechnicianSolution] (TechnicianSolutionID, TechnicianSolutionName)
                    VALUES (@TechnicianSolutionID, @TechnicianSolutionName)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@TechnicianSolutionID", solutionId);
                    cmd.Parameters.AddWithValue("@TechnicianSolutionName", solutionName);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Technician Solution saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] TechnicianSolutionDto? model)
        {
            var solutionId = model?.TechnicianSolutionID?.Trim();
            if (string.IsNullOrWhiteSpace(solutionId))
            {
                return BadRequest("Invalid Technician Solution ID.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardTechnicianSolution] WHERE TechnicianSolutionID = @TechnicianSolutionID";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@TechnicianSolutionID", solutionId);

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound("Technician Solution record not found.");
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class TechnicianSolutionDto
        {
            public string? OriginalTechnicianSolutionID { get; set; }
            public string? TechnicianSolutionID { get; set; }
            public string? TechnicianSolutionName { get; set; }
        }
    }
}