using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class ReceiverModel : PageModel
    {
        private readonly string _connectionString;

        public ReceiverModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("MyConnectionSting");
        }

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<ReceiverDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string sql = "SELECT ReceiverID, ReceiverName FROM [dbo].[JobCardReceiver] ORDER BY ReceiverID";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new ReceiverDto
                                {
                                    ReceiverID = reader["ReceiverID"]?.ToString(),
                                    ReceiverName = reader["ReceiverName"]?.ToString()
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<ReceiverDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (string.IsNullOrWhiteSpace(item.ReceiverID) || string.IsNullOrWhiteSpace(item.ReceiverName))
            {
                return BadRequest("Receiver ID and Receiver Name are required.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    // UPDATE MODE
                    if (!string.IsNullOrWhiteSpace(item.OriginalReceiverID))
                    {
                        string updateSql = @"
                            UPDATE [dbo].[JobCardReceiver]
                            SET ReceiverName = @ReceiverName
                            WHERE ReceiverID = @OriginalReceiverID";

                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@ReceiverName", item.ReceiverName.Trim());
                            cmd.Parameters.AddWithValue("@OriginalReceiverID", item.OriginalReceiverID.Trim());

                            int rowsAffected = await cmd.ExecuteNonQueryAsync();
                            if (rowsAffected == 0)
                            {
                                return NotFound("Record not found for update.");
                            }
                        }

                        return new JsonResult(new { success = true, message = "Receiver updated successfully!" });
                    }
                    // INSERT MODE
                    else
                    {
                        string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardReceiver] WHERE ReceiverID = @ReceiverID";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@ReceiverID", item.ReceiverID.Trim());
                            int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                            if (exists > 0)
                            {
                                return BadRequest($"Receiver ID '{item.ReceiverID}' already exists.");
                            }
                        }

                        string insertSql = @"
                            INSERT INTO [dbo].[JobCardReceiver] (ReceiverID, ReceiverName)
                            VALUES (@ReceiverID, @ReceiverName)";

                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@ReceiverID", item.ReceiverID.Trim());
                            cmd.Parameters.AddWithValue("@ReceiverName", item.ReceiverName.Trim());
                            await cmd.ExecuteNonQueryAsync();
                        }

                        return new JsonResult(new { success = true, message = "Receiver saved successfully!" });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] ReceiverDto model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.ReceiverID))
            {
                return BadRequest("Invalid Receiver ID.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string deleteSql = "DELETE FROM [dbo].[JobCardReceiver] WHERE ReceiverID = @ReceiverID";
                    using (SqlCommand cmd = new SqlCommand(deleteSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ReceiverID", model.ReceiverID.Trim());
                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("Receiver record not found.");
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

        public class ReceiverDto
        {
            public string? OriginalReceiverID { get; set; }
            public string? ReceiverID { get; set; }
            public string? ReceiverName { get; set; }
        }




    }
}