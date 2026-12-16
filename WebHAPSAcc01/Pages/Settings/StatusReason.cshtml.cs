using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class StatusReasonModel : PageModel
    {
        private readonly IConfiguration _config;

        public StatusReasonModel(IConfiguration config)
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

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<StatusReasonDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = "SELECT StatusReasonID, StatusReasonName FROM [dbo].[JobCardStatusReason] ORDER BY StatusReasonID";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new StatusReasonDto
                                {
                                    StatusReasonID = reader["StatusReasonID"]?.ToString(),
                                    StatusReasonName = reader["StatusReasonName"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return new JsonResult(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error loading data: " + ex.Message);
            }
        }

        // CREATE & UPDATE: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<StatusReasonDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (string.IsNullOrWhiteSpace(item.StatusReasonID) || string.IsNullOrWhiteSpace(item.StatusReasonName))
            {
                return BadRequest("Status Reason ID and Status Reason Name are required.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    // UPDATE MODE
                    if (!string.IsNullOrWhiteSpace(item.OriginalStatusReasonID))
                    {
                        string updateSql = @"
                            UPDATE [dbo].[JobCardStatusReason]
                            SET StatusReasonName = @StatusReasonName
                            WHERE StatusReasonID = @OriginalStatusReasonID";

                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@StatusReasonName", item.StatusReasonName.Trim());
                            cmd.Parameters.AddWithValue("@OriginalStatusReasonID", item.OriginalStatusReasonID.Trim());

                            int rowsAffected = await cmd.ExecuteNonQueryAsync();
                            if (rowsAffected == 0)
                            {
                                return NotFound("Record not found for update.");
                            }
                        }

                        return new JsonResult(new { success = true, message = "Status Reason updated successfully!" });
                    }
                    // INSERT MODE
                    else
                    {
                        string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardStatusReason] WHERE StatusReasonID = @StatusReasonID";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@StatusReasonID", item.StatusReasonID.Trim());
                            int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                            if (exists > 0)
                            {
                                return BadRequest($"Status Reason ID '{item.StatusReasonID}' already exists.");
                            }
                        }

                        string insertSql = @"
                            INSERT INTO [dbo].[JobCardStatusReason] (StatusReasonID, StatusReasonName)
                            VALUES (@StatusReasonID, @StatusReasonName)";

                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@StatusReasonID", item.StatusReasonID.Trim());
                            cmd.Parameters.AddWithValue("@StatusReasonName", item.StatusReasonName.Trim());
                            await cmd.ExecuteNonQueryAsync();
                        }

                        return new JsonResult(new { success = true, message = "Status Reason saved successfully!" });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] StatusReasonDto model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.StatusReasonID))
            {
                return BadRequest("Invalid Status Reason ID.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string deleteSql = "DELETE FROM [dbo].[JobCardStatusReason] WHERE StatusReasonID = @StatusReasonID";
                    using (SqlCommand cmd = new SqlCommand(deleteSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@StatusReasonID", model.StatusReasonID.Trim());
                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("Status Reason record not found.");
                        }
                    }
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class StatusReasonDto
        {
            public string? OriginalStatusReasonID { get; set; }
            public string? StatusReasonID { get; set; }
            public string? StatusReasonName { get; set; }
        }







    }
}
