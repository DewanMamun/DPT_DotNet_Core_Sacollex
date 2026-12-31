using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class UserSettingsModel : PageModel
    {
        private readonly IConfiguration _config;

        public UserSettingsModel(IConfiguration config)
        {
            _config = config;
        }

       
        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        // DROPDOWN: ?handler=LoadDropdown
        public async Task<IActionResult> OnGetLoadDropdownAsync()
        {
            var list = new List<UserDropdownDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = @"
                        SELECT UserID, UserName, UserGroup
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
                                list.Add(new UserDropdownDto
                                {
                                    UserID = reader["UserID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["UserID"]),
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
            var list = new List<UserSettingsDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = @"
                        SELECT UserID, UserName, UserGroup, UserLevel, UserMobile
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
                                list.Add(new UserSettingsDto
                                {
                                    UserID = reader["UserID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["UserID"]),
                                    UserName = reader["UserName"]?.ToString(),
                                    UserGroup = reader["UserGroup"]?.ToString(),
                                    UserLevel = reader["UserLevel"]?.ToString(),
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

        // UPDATE ONLY UserLevel & UserMobile: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<UserSettingsUpdateDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (item.UserID <= 0)
            {
                return BadRequest("User is required.");
            }

            if (string.IsNullOrWhiteSpace(item.UserLevel))
            {
                return BadRequest("User Level is required.");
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
                        SET UserLevel = @UserLevel,
                            UserMobile = @UserMobile
                        WHERE UserID = @UserID
                          AND (UserGroup = N'Service')";

                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", item.UserID);
                        cmd.Parameters.AddWithValue("@UserLevel", item.UserLevel.Trim());
                        cmd.Parameters.AddWithValue("@UserMobile", item.UserMobile.Trim());

                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("User record not found.");
                        }
                    }
                }

                return new JsonResult(new { success = true, message = "User level and mobile number updated successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        public class UserDropdownDto
        {
            public int UserID { get; set; }
            public string? UserName { get; set; }
            public string? UserGroup { get; set; }
        }

        public class UserSettingsDto
        {
            public int UserID { get; set; }
            public string? UserName { get; set; }
            public string? UserGroup { get; set; }
            public string? UserLevel { get; set; }
            public string? UserMobile { get; set; }
        }

        public class UserSettingsUpdateDto
        {
            public int UserID { get; set; }
            public string? UserLevel { get; set; }
            public string? UserMobile { get; set; }
        }
    }
}