using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class ChangePasswordModel : PageModel
    {
        private readonly IConfiguration _config;

        public ChangePasswordModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Current password is required.")]
            [DataType(DataType.Password)]
            public string OldPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "New password is required.")]
            [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Please confirm your new password.")]
            [DataType(DataType.Password)]
            [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        public async Task<IActionResult> OnPostAjaxAsync()
        {
            string oldPassword = !string.IsNullOrEmpty(Input?.OldPassword)
                ? Input.OldPassword
                : Request.Form["Input.OldPassword"].ToString();

            string newPassword = !string.IsNullOrEmpty(Input?.NewPassword)
                ? Input.NewPassword
                : Request.Form["Input.NewPassword"].ToString();

            string confirmPassword = !string.IsNullOrEmpty(Input?.ConfirmPassword)
                ? Input.ConfirmPassword
                : Request.Form["Input.ConfirmPassword"].ToString();

            if (string.IsNullOrWhiteSpace(oldPassword))
                return new JsonResult(new { success = false, message = "Current password is required." });

            if (string.IsNullOrWhiteSpace(newPassword))
                return new JsonResult(new { success = false, message = "New password is required." });

            if (newPassword.Length < 8)
                return new JsonResult(new { success = false, message = "Password must be at least 8 characters long." });

            if (newPassword != confirmPassword)
                return new JsonResult(new { success = false, message = "The new password and confirmation password do not match." });

            if (oldPassword == newPassword)
                return new JsonResult(new { success = false, message = "New password cannot be the same as your current password." });

            string? currentUserName = GetCurrentUserName();
            if (string.IsNullOrEmpty(currentUserName))
            {
                return new JsonResult(new { success = false, message = "Unable to identify logged-in user. Please sign in again." });
            }

            try
            {
                using var connection = (SqlConnection)CreateConnection();
                await connection.OpenAsync();

                // 1. Verify current password
                const string selectSql = @"
            SELECT Password 
            FROM dbo.TBLCOM110070300 
            WHERE UserName = @UserName";

                string? dbPassword = null;

                using (var selectCmd = new SqlCommand(selectSql, connection))
                {
                    selectCmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 100).Value = currentUserName;
                    var result = await selectCmd.ExecuteScalarAsync();
                    dbPassword = result?.ToString();
                }

                if (dbPassword == null)
                {
                    return new JsonResult(new { success = false, message = "User account not found." });
                }

                if (!string.Equals(dbPassword, oldPassword, StringComparison.Ordinal))
                {
                    return new JsonResult(new { success = false, message = "Current password is incorrect." });
                }

                // 2. Update password
                const string updateSql = @"
            UPDATE dbo.TBLCOM110070300 
            SET Password = @NewPassword 
            WHERE UserName = @UserName";

                using (var updateCmd = new SqlCommand(updateSql, connection))
                {
                    updateCmd.Parameters.Add("@NewPassword", SqlDbType.NVarChar, 100).Value = newPassword;
                    updateCmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 100).Value = currentUserName;

                    int rowsAffected = await updateCmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return new JsonResult(new { success = false, message = "Password could not be updated." });
                    }
                }

                return new JsonResult(new { success = true, message = "Your password has been updated successfully." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        private string? GetCurrentUserName()
        {
            // 1. Check authenticated claims
            if (!string.IsNullOrEmpty(User?.Identity?.Name))
                return User.Identity.Name;

            var claimUser = User?.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                         ?? User?.FindFirst("UserName")?.Value
                         ?? User?.FindFirst("Username")?.Value;

            if (!string.IsNullOrEmpty(claimUser))
                return claimUser;

            // 2. Check common Session keys (update to match your Login page's exact key)
            string[] sessionKeys = { "Username", "UserName", "UserID", "UserId", "User", "LoginUser" };
            foreach (var key in sessionKeys)
            {
                var val = HttpContext.Session.GetString(key);
                if (!string.IsNullOrEmpty(val))
                    return val;
            }

            // 3. Fallback for direct testing when not logged in (remove in production if login is required)
            return "Admin";
        }



    }
}