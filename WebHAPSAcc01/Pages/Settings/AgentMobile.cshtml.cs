using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class AgentMobileModel : PageModel
    {
        private readonly IConfiguration _config;

        public AgentMobileModel(IConfiguration config)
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

        // DROPDOWN: ?handler=LoadDropdown
        public async Task<IActionResult> OnGetLoadDropdownAsync()
        {
            var list = new List<AgentDropdownDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = @"
                        SELECT UserName, UserGroup
                        FROM dbo.TBLCOM110070300
                        WHERE (UserGroup = N'Service')
                        ORDER BY UserName ASC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new AgentDropdownDto
                                {
                                    UserName = reader["UserName"]?.ToString(),
                                    UserGroup = reader["UserGroup"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return new JsonResult(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error loading dropdown: " + ex.Message);
            }
        }

        // READ TABLE: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<AgentMobileDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection( _config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = @"
                        SELECT UserName, UserMobile
                        FROM dbo.TBLCOM110070300
                        WHERE (UserGroup = N'Service')
                        ORDER BY UserName ASC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new AgentMobileDto
                                {
                                    UserName = reader["UserName"]?.ToString(),
                                    UserMobile = reader["UserMobile"]?.ToString()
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

        // UPDATE ONLY: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<AgentMobileDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (string.IsNullOrWhiteSpace(item.UserName))
            {
                return BadRequest("Agent / User Name is required.");
            }

            if (string.IsNullOrWhiteSpace(item.UserMobile))
            {
                return BadRequest("Mobile Number is required.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string updateSql = @"
                        UPDATE dbo.TBLCOM110070300
                        SET UserMobile = @UserMobile
                        WHERE UserName = @UserName
                          AND (UserGroup = N'Service')";

                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserMobile", item.UserMobile.Trim());
                        cmd.Parameters.AddWithValue("@UserName", item.UserName.Trim());

                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("Agent record not found.");
                        }
                    }
                }

                return new JsonResult(new { success = true, message = "Mobile number updated successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        public class AgentDropdownDto
        {
            public string? UserName { get; set; }
            public string? UserGroup { get; set; }
        }

        public class AgentMobileDto
        {
            public string? UserName { get; set; }
            public string? UserMobile { get; set; }
        }








    }
}
