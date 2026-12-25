using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class JobStatusModel : PageModel
    {
        private readonly IConfiguration _config;

        public JobStatusModel(IConfiguration config)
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
            var list = new List<JobStatusDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT JobStatusID, JobStatusName
                    FROM [dbo].[JobCardStatus]
                    ORDER BY JobStatusID";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new JobStatusDto
                    {
                        JobStatusID = reader["JobStatusID"]?.ToString(),
                        JobStatusName = reader["JobStatusName"]?.ToString()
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<JobStatusDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];
            var statusId = item.JobStatusID?.Trim();
            var statusName = item.JobStatusName?.Trim();
            var originalId = item.OriginalJobStatusID?.Trim();

            if (string.IsNullOrWhiteSpace(statusId) || string.IsNullOrWhiteSpace(statusName))
            {
                return BadRequest("Job Status ID and Job Status Name are required.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (!string.IsNullOrWhiteSpace(originalId))
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardStatus]
                        SET JobStatusName = @JobStatusName
                        WHERE JobStatusID = @OriginalJobStatusID";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@JobStatusName", statusName);
                    cmd.Parameters.AddWithValue("@OriginalJobStatusID", originalId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return NotFound("Record not found for update.");
                    }

                    return new JsonResult(new { success = true, message = "Job Status updated successfully!" });
                }

                // INSERT MODE
                const string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardStatus] WHERE JobStatusID = @JobStatusID";
                await using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@JobStatusID", statusId);
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Job Status ID '{statusId}' already exists.");
                    }
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardStatus] (JobStatusID, JobStatusName)
                    VALUES (@JobStatusID, @JobStatusName)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@JobStatusID", statusId);
                    cmd.Parameters.AddWithValue("@JobStatusName", statusName);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Job Status saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] JobStatusDto? model)
        {
            var statusId = model?.JobStatusID?.Trim();
            if (string.IsNullOrWhiteSpace(statusId))
            {
                return BadRequest("Invalid Job Status ID.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardStatus] WHERE JobStatusID = @JobStatusID";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@JobStatusID", statusId);

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound("Job Status record not found.");
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class JobStatusDto
        {
            public string? OriginalJobStatusID { get; set; }
            public string? JobStatusID { get; set; }
            public string? JobStatusName { get; set; }
        }




     











    }
}