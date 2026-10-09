using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using WebHAPSAcc01.Controllers;
using WebSacollex.Models;

namespace WebSacollex.Pages.Home
{
    public class ApprovalTemplateModel : PageModel
    {

        private readonly ILogger<ApprovalTemplateModel> _logger;
        private readonly IConfiguration _configuration;

        public ApprovalTemplateModel(ILogger<ApprovalTemplateModel> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }



        public string User { get; set; }
        public List<UserModel> UserList { get; set; } = new();
        public class UserModel
        {
            public int UserID { get; set; }
            public string UserName { get; set; }
        }
        public IActionResult OnGet()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToPage("/Views/Login");
            }

            User = username;
            ViewData["User"] = username;

            // 2. Directly assign database results to the class property
            UserList = GetUsersFromDatabase();

            return Page(); 
        }

        private List<UserModel> GetUsersFromDatabase()
        {
            //Always instantiate the list first so it's never null
            var users = new List<UserModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string query = "SELECT UserID, UserName FROM dbo.TBLCOM110070300 ORDER BY UserName";

                using (var cmd = new SqlCommand(query, conn))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new UserModel
                            {
                                UserID = reader["UserID"] != DBNull.Value ? Convert.ToInt32(reader["UserID"]) : 0,
                                UserName = reader["UserName"] != DBNull.Value ? reader["UserName"].ToString() : string.Empty
                            });
                        }
                    }
                }
            }


            return users;
        }




        // GET Handler for AJAX requests fetching approval stages
        public async Task<IActionResult> OnGetGetApprovalStagesAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var stagesList = new List<SaveApprovalStageDto>();

            try
            {
    
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    string query = @"SELECT DocumentType, Stages, StageName 
                                     FROM comDocumentStage 
                                     WHERE RTRIM(LTRIM(DocumentType)) = RTRIM(LTRIM(@DocumentType))";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@DocumentType", SqlDbType.NChar).Value = documentType.Trim();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                stagesList.Add(new SaveApprovalStageDto
                                {
                                    DocumentType = reader["DocumentType"]?.ToString()?.Trim(),
                                    Stages = reader["Stages"]?.ToString()?.Trim(),
                                    StageName = reader["StageName"]?.ToString()?.Trim()
                                });
                            }
                        }
                    }
                }

                return new JsonResult(stagesList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching approval stages.");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }




        // DTO model for the incoming JSON data from JavaScript
        public class SaveApprovalStageDto
        {
            public string DocumentType { get; set; }
            public string Stages { get; set; }
            public string StageName { get; set; }
        }


        public async Task<IActionResult> OnPostSaveApprovalStagesAsync([FromBody] List<SaveApprovalStageDto> model)
        {
            if (model == null || !model.Any())
                return BadRequest("No items received.");

            try
            {
            
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    // SQL Upsert Logic: Updates StageName if (DocumentType + Stages) match, otherwise Inserts a new row.
                    string query = @"
                        IF EXISTS (SELECT 1 FROM comDocumentStage WHERE DocumentType = @DocumentType AND Stages = @Stages)
                            BEGIN
                                UPDATE comDocumentStage
                                SET StageName = @StageName
                                WHERE DocumentType = @DocumentType AND Stages = @Stages
                            END
                        ELSE
                            BEGIN
                                INSERT INTO comDocumentStage (DocumentType, Stages, StageName)
                                VALUES (@DocumentType, @Stages, @StageName)
                            END";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        foreach (var item in model)
                        {
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add("@DocumentType", SqlDbType.NChar).Value = (object)item.DocumentType ?? DBNull.Value;
                            cmd.Parameters.Add("@Stages", SqlDbType.NChar).Value = (object)item.Stages ?? DBNull.Value;

                            if (string.IsNullOrWhiteSpace(item.StageName))
                            {
                                cmd.Parameters.Add("@StageName", SqlDbType.NChar).Value = DBNull.Value;
                            }
                            else
                            {
                                cmd.Parameters.Add("@StageName", SqlDbType.NChar).Value = item.StageName;
                            }

                            await cmd.ExecuteNonQueryAsync();
                        }
                    }
                }

                return new JsonResult(new { success = true, message = "Saved/Updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving approval stages.");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }



        // DTO model for the incoming JSON data from JavaScript for Document Groups
        public class SaveDocumentGroupDto
        {
            public int UserID { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public IActionResult OnPostSaveDocumentGroupAsync([FromBody] List<SaveDocumentGroupDto> model)
        {
            if (model == null || !model.Any())
                return BadRequest("No items received.");

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"
                            IF EXISTS (SELECT 1 FROM comDocumentGroup WHERE UserID = @UserID AND GroupName = @GroupName)
                                BEGIN
                                    UPDATE comDocumentGroup
                                    SET GroupName = @GroupName
                                    WHERE UserID = @UserID AND GroupName = @GroupName
                                END
                            ELSE
                                BEGIN
                                    INSERT INTO comDocumentGroup (UserID, GroupName, Stage)
                                    VALUES (@UserID, @GroupName, @Stage)
                                END";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    foreach (var item in model)
                    {
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = (object)item.UserID ?? DBNull.Value;
                        cmd.Parameters.Add("@GroupName", SqlDbType.NChar).Value = (object)item.GroupName ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage", SqlDbType.NChar).Value = (object)item.Stage ?? DBNull.Value;

                        if (string.IsNullOrWhiteSpace(item.GroupName))
                        {
                            cmd.Parameters.Add("@StageName", SqlDbType.NChar).Value = DBNull.Value;
                        }
                        else
                        {
                            cmd.Parameters.Add("@StageName", SqlDbType.NChar).Value = item.GroupName;
                        }


                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return new JsonResult(new { success = true, message = "Saved/Updated successfully!" });
        }








    }



}


