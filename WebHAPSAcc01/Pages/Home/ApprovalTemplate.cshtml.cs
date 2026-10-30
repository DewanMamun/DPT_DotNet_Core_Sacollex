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
                string query = "SELECT  TOP (100) PERCENT UserID, UserName  FROM     dbo.TBLCOM110070300 WHERE  (UserName <> N'Admin')  ORDER BY UserName";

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


        public IActionResult OnPostEditDocumentGroupAsync([FromBody] SaveDocumentGroupDto model)
        {
            if (model == null)
            {
                // Return JSON instead of plain text string so fetch().json() doesn't break
                return new JsonResult(new { success = false, message = "No data received." });
            }

            if (HasRelatedTemplateData(model.GroupName, model.DocumentType, model.Stage))
            {
                return new JsonResult(new { success = false, message = "Cannot edit as this stage is currently used in DocumentTemplate." });
            }
            else
            {
                return new JsonResult(new { success = true });
            }
        }

        public IActionResult OnPostDeleteDocumentGroupAsync([FromBody] SaveDocumentGroupDto model)
        {
            if (model == null)
                return BadRequest("No data received.");

            // 1. Check if the stage is used before deleting using a private helper method
            if (HasRelatedTemplateData(model.GroupName, model.DocumentType, model.Stage))
            {
                return new JsonResult(new { success = false, message = "Cannot delete as this stage is currently used in DocumentTemplate." });
            }


            // 2. Perform the deletion if the check passes
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();


                // 1. Check if the stage is used in comDocumentTemplate before deleting
                if (HasRelatedTemplateData(model.GroupName, model.DocumentType, model.Stage))
                {
                    return new JsonResult(new { success = false, message = "Cannot delete as this group is last record and currently used in DocumentTemplate." });
                }

                // 2. Perform the deletion if the check passes

                string deleteQuery = "DELETE FROM comDocumentGroup WHERE UserID = @UserID AND GroupName = @GroupName AND Stage = @Stage AND DocumentType = @DocumentType";

                using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn))
                {
                    deleteCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = model.UserID;
                    deleteCmd.Parameters.Add("@GroupName", SqlDbType.NVarChar).Value = (object)model.GroupName ?? DBNull.Value;
                    deleteCmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = (object)model.Stage ?? DBNull.Value;
                    deleteCmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)model.DocumentType ?? DBNull.Value;

                    int rowsAffected = deleteCmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        return new JsonResult(new { success = true, message = "Deleted successfully!" });
                    }
                    else
                    {
                        return new JsonResult(new { success = false, message = "No matching record found to delete." });
                    }
                }
            }
        }


        private bool HasRelatedTemplateData(string myGroupName, string myDocumentType, string myStage)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                // 1. Check if the group name exists more than once in the comDocumentGroup table
                string groupNoQuery = "SELECT COUNT(GroupName) FROM dbo.comDocumentGroup WHERE GroupName = @GroupName AND DocumentType = @DocumentType";

                using (SqlCommand groupCmd = new SqlCommand(groupNoQuery, conn))
                {
                    groupCmd.Parameters.Add("@GroupName", SqlDbType.NVarChar).Value = (object)myGroupName ?? DBNull.Value;
                    groupCmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)myDocumentType ?? DBNull.Value;

                    object result = groupCmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        int groupNo = Convert.ToInt32(result);

                        if (groupNo > 1)
                        {
                            return false;
                        }
                    }
                }

                // 2. Validate and map the stage using a traditional switch statement (removes warnings on older C# versions)
                string stageColumn = null;
                switch (myStage)
                {
                    case "Stage01":
                    case "Stage02":
                    case "Stage03":
                    case "Stage04":
                    case "Stage05":
                        stageColumn = myStage;
                        break;
                    default:
                        return false;
                }

                // 3. Check if the group name is used in the comDocumentTemplate table for the specified stage
                string checkQuery = string.Format("SELECT COUNT(1) FROM dbo.comDocumentTemplate WHERE {0} = @StageValue AND DocumentType = @DocumentType", stageColumn);

                using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.Add("@StageValue", SqlDbType.NVarChar).Value = (object)myGroupName ?? DBNull.Value;
                    checkCmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)myDocumentType ?? DBNull.Value;

                    int existingCount = (int)checkCmd.ExecuteScalar();

                    return existingCount > 0;
                }
            }
        }



        public async Task<IActionResult> OnGeCheckDocumentGroupAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<SaveDocumentGroupDto>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT     DocumentType, Stage01
                            FROM         dbo.comDocumentTemplate
                            WHERE     (DocumentType = @DocumentType) AND (Stage01 = @Stage)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage05";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new SaveDocumentGroupDto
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


        public List<DocumentStage01> dataStage01 { get; set; } = new();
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


        public class DocumentStage02
        {
            public string DocumentType { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentStage02Async(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<DocumentStage02>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT DISTINCT DocumentType, GroupName, Stage
                                FROM         dbo.comDocumentGroup
                                WHERE     (Stage = @Stage) AND (DocumentType = @DocumentType)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage02";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new DocumentStage02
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

        public class DocumentStage03
        {
            public string DocumentType { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentStage03Async(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<DocumentStage03>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT DISTINCT DocumentType, GroupName, Stage
                                FROM         dbo.comDocumentGroup
                                WHERE     (Stage = @Stage) AND (DocumentType = @DocumentType)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage03";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new DocumentStage03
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



        public class DocumentStage04
        {
            public string DocumentType { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentStage04Async(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<DocumentStage04>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT DISTINCT DocumentType, GroupName, Stage
                                FROM         dbo.comDocumentGroup
                                WHERE     (Stage = @Stage) AND (DocumentType = @DocumentType)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage04";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new DocumentStage04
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

        public class DocumentStage05
        {
            public string DocumentType { get; set; }
            public string GroupName { get; set; }
            public string Stage { get; set; }
        }


        public async Task<IActionResult> OnGetLoadDocumentStage05Async(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentStages = new List<DocumentStage05>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT DISTINCT DocumentType, GroupName, Stage
                                FROM         dbo.comDocumentGroup
                                WHERE     (Stage = @Stage) AND (DocumentType = @DocumentType)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Stage", SqlDbType.NVarChar).Value = "Stage05";
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();


                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentStages.Add(new DocumentStage05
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






        // DTO model for the incoming JSON data from JavaScript for Document Stages
        public class SaveDocumentTemplateDto
        {
            public string OriginalDocumentType { get; set; }
            public int OriginalUserID { get; set; }

            public string DocumentType { get; set; }
            public int UserID { get; set; }
            public string Stage01 { get; set; }
            public string Stage02 { get; set; }
            public string Stage03 { get; set; }
            public string Stage04 { get; set; }
            public string Stage05 { get; set; }
            public decimal Allowance { get; set; }
            public decimal DA { get; set; }
        }


        public IActionResult OnPostSaveDocumentTemplateAsync([FromBody] List<SaveDocumentTemplateDto> model)
        {
            if (model == null || !model.Any())
                return BadRequest("No items received.");

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                // Check if the original row exists using its PREVIOUS values
                string query = @"
                                IF EXISTS (SELECT 1 FROM comDocumentTemplate WHERE UserID = @OriginalUserID  AND DocumentType = @OriginalDocumentType)
                                    BEGIN
                                        -- Update the existing row with the new values
                                        UPDATE comDocumentTemplate
                                        SET DocumentType=@DocumentType, UserID=@UserID, Stage01=@Stage01, Stage02=@Stage02, Stage03=@Stage03, Stage04=@Stage04, Stage05=@Stage05, DA=@DA, Allowance=@Allowance
                                        WHERE UserID = @OriginalUserID AND DocumentType = @OriginalDocumentType
                                    END
                                ELSE
                                    BEGIN
                                        -- Otherwise, it's a completely new row or the unique key changed, so INSERT
                                        INSERT INTO comDocumentTemplate (UserID, DocumentType, Stage01, Stage02, Stage03, Stage04, Stage05, DA, Allowance)
                                        VALUES (@UserID, @DocumentType, @Stage01, @Stage02, @Stage03, @Stage04, @Stage05, @DA, @Allowance)
                                    END";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    foreach (var item in model)
                    {
                        cmd.Parameters.Clear();

                        cmd.Parameters.Add("@OriginalUserID", SqlDbType.Int).Value = item.OriginalUserID;
                        cmd.Parameters.Add("@OriginalDocumentType", SqlDbType.NVarChar).Value = (object)item.OriginalDocumentType ?? DBNull.Value;


                        cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)item.DocumentType ?? DBNull.Value;
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = item.UserID;
                        cmd.Parameters.Add("@Stage01", SqlDbType.NVarChar).Value = (object)item.Stage01 ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage02", SqlDbType.NVarChar).Value = (object)item.Stage02 ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage03", SqlDbType.NVarChar).Value = (object)item.Stage03 ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage04", SqlDbType.NVarChar).Value = (object)item.Stage04 ?? DBNull.Value;
                        cmd.Parameters.Add("@Stage05", SqlDbType.NVarChar).Value = (object)item.Stage05 ?? DBNull.Value;
                        cmd.Parameters.Add("@Allowance", SqlDbType.Decimal).Value = item.Allowance;
                        cmd.Parameters.Add("@DA", SqlDbType.Decimal).Value = item.DA;
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return new JsonResult(new { success = true, message = "Saved/Updated successfully!" });
        }







        public class DocumentTemplate
        {
            public string DocumentType { get; set; }
            public int UserID { get; set; }
            public string UserName { get; set; }
            public string Stage01 { get; set; }
            public string Stage02 { get; set; }
            public string Stage03 { get; set; }
            public string Stage04 { get; set; }
            public string Stage05 { get; set; }
            public decimal Allowance { get; set; } = 0;
            public decimal DA { get; set; } = 0;
        }


        public async Task<IActionResult> OnGetLoadDocumentTemplateAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var documentGroups = new List<DocumentTemplate>();


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                await conn.OpenAsync();

                string query = @"SELECT     TOP (100) PERCENT dbo.comDocumentTemplate.DocumentType, dbo.comDocumentTemplate.UserID, dbo.TBLCOM110070300.UserName, dbo.comDocumentTemplate.Stage01, 
                                                  dbo.comDocumentTemplate.Stage02, dbo.comDocumentTemplate.Stage03, dbo.comDocumentTemplate.Stage04, dbo.comDocumentTemplate.Stage05, dbo.comDocumentTemplate.Allowance, 
                                                  dbo.comDocumentTemplate.DA
                            FROM         dbo.comDocumentTemplate INNER JOIN
                                                  dbo.TBLCOM110070300 ON dbo.comDocumentTemplate.UserID = dbo.TBLCOM110070300.UserID
                            WHERE     (dbo.comDocumentTemplate.DocumentType = @DocumentType)
                            ORDER BY dbo.TBLCOM110070300.UserName, dbo.comDocumentTemplate.Stage01, dbo.comDocumentTemplate.Stage02, dbo.comDocumentTemplate.Stage03, dbo.comDocumentTemplate.Stage04, 
                                                  dbo.comDocumentTemplate.Stage05";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = documentType.Trim();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            documentGroups.Add(new DocumentTemplate
                            {
                                DocumentType = reader["DocumentType"] != DBNull.Value ? reader["DocumentType"].ToString() : string.Empty,
                                UserID = reader["UserID"] != DBNull.Value ? Convert.ToInt32(reader["UserID"]) : 0,
                                UserName = reader["UserName"] != DBNull.Value ? reader["UserName"].ToString() : string.Empty,
                                Stage01 = reader["Stage01"] != DBNull.Value ? reader["Stage01"].ToString() : string.Empty,
                                Stage02 = reader["Stage02"] != DBNull.Value ? reader["Stage02"].ToString() : string.Empty,
                                Stage03 = reader["Stage03"] != DBNull.Value ? reader["Stage03"].ToString() : string.Empty,
                                Stage04 = reader["Stage04"] != DBNull.Value ? reader["Stage04"].ToString() : string.Empty,
                                Stage05 = reader["Stage05"] != DBNull.Value ? reader["Stage05"].ToString() : string.Empty,
                                Allowance = reader["Allowance"] != DBNull.Value ? Convert.ToDecimal(reader["Allowance"]) : 0,
                                DA = reader["DA"] != DBNull.Value ? Convert.ToDecimal(reader["DA"]) : 0
                            });
                        }
                    }
                }
            }

            return new JsonResult(documentGroups);
        }




        public IActionResult OnPostDeleteDocumentTemplateAsync([FromBody] SaveDocumentTemplateDto model)
        {
            if (model == null)
                return BadRequest("No data received.");

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "DELETE FROM comDocumentTemplate WHERE UserID = @UserID AND DocumentType = @DocumentType";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = model.UserID;
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NVarChar).Value = (object)model.DocumentType ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }

            return new JsonResult(new { success = true, message = "Deleted successfully!" });
        }






    }



}


