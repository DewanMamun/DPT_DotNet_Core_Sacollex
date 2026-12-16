using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class TransportTypeModel : PageModel
    {
        private readonly IConfiguration _config;

        public TransportTypeModel(IConfiguration config)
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
            var list = new List<JobCardTransportDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = "SELECT TransportID, TransportName FROM [dbo].[JobCardTransport] ORDER BY TransportID";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new JobCardTransportDto
                                {
                                    TransportID = reader["TransportID"]?.ToString(),
                                    TransportName = reader["TransportName"]?.ToString()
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<JobCardTransportDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (string.IsNullOrWhiteSpace(item.TransportID) || string.IsNullOrWhiteSpace(item.TransportName))
            {
                return BadRequest("Transport ID and Transport Name are required.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    // UPDATE MODE: OriginalTransportID is provided
                    if (!string.IsNullOrWhiteSpace(item.OriginalTransportID))
                    {
                        string updateSql = @"
                            UPDATE [dbo].[JobCardTransport]
                            SET TransportName = @TransportName
                            WHERE TransportID = @OriginalTransportID";

                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@TransportName", item.TransportName.Trim());
                            cmd.Parameters.AddWithValue("@OriginalTransportID", item.OriginalTransportID.Trim());

                            int rowsAffected = await cmd.ExecuteNonQueryAsync();
                            if (rowsAffected == 0)
                            {
                                return NotFound("Record not found for update.");
                            }
                        }

                        return new JsonResult(new { success = true, message = "Transport updated successfully!" });
                    }
                    // INSERT MODE: OriginalTransportID is null/empty
                    else
                    {
                        // Check duplicate TransportID
                        string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardTransport] WHERE TransportID = @TransportID";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@TransportID", item.TransportID.Trim());
                            int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                            if (exists > 0)
                            {
                                return BadRequest($"Transport ID '{item.TransportID}' already exists.");
                            }
                        }

                        string insertSql = @"
                            INSERT INTO [dbo].[JobCardTransport] (TransportID, TransportName)
                            VALUES (@TransportID, @TransportName)";

                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@TransportID", item.TransportID.Trim());
                            cmd.Parameters.AddWithValue("@TransportName", item.TransportName.Trim());
                            await cmd.ExecuteNonQueryAsync();
                        }

                        return new JsonResult(new { success = true, message = "Transport saved successfully!" });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] JobCardTransportDto model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.TransportID))
            {
                return BadRequest("Invalid Transport ID.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string deleteSql = "DELETE FROM [dbo].[JobCardTransport] WHERE TransportID = @TransportID";
                    using (SqlCommand cmd = new SqlCommand(deleteSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@TransportID", model.TransportID.Trim());
                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("Transport record not found.");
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

        public class JobCardTransportDto
        {
            public string? OriginalTransportID { get; set; }
            public string? TransportID { get; set; }
            public string? TransportName { get; set; }
        }






    }
}
