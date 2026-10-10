using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Xml.Linq;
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
            public int OriginalUserID { get; set; }
            public string OriginalGroupName { get; set; } 
            public string OriginalStage { get; set; }

            public string DocumentType { get; set; }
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

                // Check if the original row exists using its PREVIOUS values
                string query = @"
                                IF EXISTS (SELECT 1 FROM comDocumentGroup WHERE UserID = @OriginalUserID AND GroupName = @OriginalGroupName AND Stage = @OriginalStage)
                                    BEGIN
                                        -- Update the existing row with the new values
                                        UPDATE comDocumentGroup
                                        SET UserID = @UserID, GroupName = @GroupName, Stage = @Stage
                                        WHERE UserID = @OriginalUserID AND GroupName = @OriginalGroupName AND Stage = @OriginalStage AND DocumentType = @DocumentType
                                    END
                                ELSE
                                    BEGIN
                                        -- Otherwise, it's a completely new row or the unique key changed, so INSERT
                                        INSERT INTO comDocumentGroup (UserID, GroupName, Stage, DocumentType)
                                        VALUES (@UserID, @GroupName, @Stage, @DocumentType)
                                    END";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    foreach (var item in model)
                    {
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add("@OriginalUserID", SqlDbType.Int).Value = item.OriginalUserID;
                        cmd.Parameters.Add("@OriginalGroupName", SqlDbType.NVarChar).Value = (object)item.OriginalGroupName ?? DBNull.Value;
                        cmd.Parameters.Add("@OriginalStage", SqlDbType.NVarChar).Value = (object)item.OriginalStage ?? DBNull.Value;
                       
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = item.UserID;
                        cmd.Parameters.Add("@GroupName", SqlDbType.NVarChar).Value = (object)item.GroupName ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = (object)item.Stage ?? DBNull.Value;
                        cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)item.DocumentType ?? DBNull.Value;

                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return new JsonResult(new { success = true, message = "Saved/Updated successfully!" });
        }



        public IActionResult OnPostDeleteDocumentGroupAsync([FromBody] SaveDocumentGroupDto model)
        {
            if (model == null)
                return BadRequest("No data received.");

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                // Include GroupName in the WHERE clause so it deletes only the exact matching row
                string query = "DELETE FROM comDocumentGroup WHERE UserID = @UserID AND GroupName = @GroupName AND Stage = @Stage AND DocumentType = @DocumentType";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = model.UserID;
                    cmd.Parameters.Add("@GroupName", SqlDbType.NVarChar).Value = (object)model.GroupName ?? DBNull.Value;
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = (object)model.Stage ?? DBNull.Value;
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)model.DocumentType ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }

            return new JsonResult(new { success = true, message = "Deleted successfully!" });
        }


     
        public class DocumentGroup
        {
            public string DocumentType { get; set; }
            public int UserID { get; set; }
            public string UserName { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentGroupsAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentGroups = new List<DocumentGroup>();


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT     TOP (100) PERCENT dbo.comDocumentGroup.DocumentType, dbo.comDocumentGroup.UserID, dbo.TBLCOM110070300.UserName, dbo.comDocumentGroup.GroupName, 
                                                      dbo.comDocumentGroup.Stage
                                FROM         dbo.comDocumentGroup INNER JOIN
                                                      dbo.TBLCOM110070300 ON dbo.comDocumentGroup.UserID = dbo.TBLCOM110070300.UserID
                                WHERE     (dbo.comDocumentGroup.DocumentType = @DocumentType)
                                ORDER BY dbo.comDocumentGroup.Stage, dbo.TBLCOM110070300.UserName, dbo.comDocumentGroup.GroupName";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentGroups.Add(new DocumentGroup
                            {
                                DocumentType = reader["DocumentType"] != DBNull.Value ? reader["DocumentType"].ToString() : string.Empty,
                                UserID = reader["UserID"] != DBNull.Value ? Convert.ToInt32(reader["UserID"]) : 0,
                                UserName = reader["UserName"] != DBNull.Value ? reader["UserName"].ToString() : string.Empty,
                                GroupName = reader["GroupName"] != DBNull.Value ? reader["GroupName"].ToString() : string.Empty,
                                Stage = reader["Stage"] != DBNull.Value ? reader["Stage"].ToString() : string.Empty
                            });
                        }
                    }
                }
            }

            return new JsonResult(documentGroups);
        }


      
        public class DocumentStage01
        {
            public string DocumentType { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentStage01Async(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<DocumentStage01>();


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT DISTINCT DocumentType, GroupName, Stage
                                FROM         dbo.comDocumentGroup
                                WHERE     (Stage = @Stage) AND (DocumentType = @DocumentType)";

                using (var cmd = new SqlCommand(query, conn))
                {   
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage01";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new DocumentStage01      
                            {
                                DocumentType = reader["DocumentType"] != DBNull.Value ? reader["DocumentType"].ToString() : string.Empty,
                                GroupName = reader["GroupName"] != DBNull.Value ? reader["GroupName"].ToString() : string.Empty,
                                Stage = reader["Stage"] != DBNull.Value ? reader["Stage"].ToString() : string.Empty
                            });
                        }
                    }
                }
            }

            return new JsonResult(documentStages);
        }





















    }



}


