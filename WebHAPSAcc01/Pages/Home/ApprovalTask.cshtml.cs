using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Home
{
    public class ApprovalTaskModel : PageModel
    {
        private readonly ILogger<ApprovalTaskModel> _logger;
        private readonly IConfiguration _configuration;

        public ApprovalTaskModel(ILogger<ApprovalTaskModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        [BindProperty(SupportsGet = true)]
        public string MenuName { get; set; }

        public string User { get; set; }

        public List<ApprovalTaskItem> TaskList { get; set; } = new();

        public class ApprovalTaskItem
        {
            public string Stages { get; set; }
            public string StagesName { get; set; }
        }

        // Single handler for HTTP GET requests
        public async Task<IActionResult> OnGetAsync()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            User = username;
            ViewData["User"] = username;

            // 2. loading stages if MenuName is provided
            if (!string.IsNullOrEmpty(MenuName))
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    string query = @"SELECT     Stages, CASE WHEN StageName IS NULL THEN Stages ELSE StageName END AS StageName, DocumentType
                                    FROM         dbo.comDocumentStage
                                    WHERE     (StageName = @StageName) AND (DocumentType = @DocumentType)";

                    using (var command = new SqlCommand(query, conn))
                    {
                        command.Parameters.AddWithValue("@StageName", MenuName);
                        command.Parameters.AddWithValue("@DocumentType", "Tour Expenses");

                        await conn.OpenAsync();

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var taskItem = new ApprovalTaskItem
                                {
                                   
                                    Stages = reader.GetString("Stages"),
                                    StagesName = reader.GetString("StageName")
                                };

                                TaskList.Add(taskItem);
                            }
                        }
                    }
                }
            }


            // 3. Load approval stages for the first task if available
            if (TaskList.Count > 0)
            {
                var firstTask = TaskList[0];
                myApprovalStage = LoadApprovalStage(firstTask.Stages);
            }



            return Page();

        }




        public List<ApprovalStages> myApprovalStage { get; set; } = new();
        public class ApprovalStages
        {
            public string? Ref { get; set; }
            public DateTime TDate { get; set; }
            public string Status { get; set; }
            public double? Amount { get; set; } = 0;
            public int IssNo { get; set; }
            public string Answer { get; set; }
            public string Stage { get; set; }
            public int SubmitID { get; set; }

        }
        public List<ApprovalStages> LoadApprovalStage(string Stage)
        {
            var username = HttpContext.Session.GetString("Username");
            var userID = FindUserId(username);

            var listOfStage = new List<ApprovalStages>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                if(username == "Admin")
                {
                    string query = @"SELECT     Ref, MAX(TDate) AS TDate, Status, Amount, MAX(IssNo) AS IssNo, Answer, Stage, SubmitID
                                    FROM         dbo.vwApprovalAuthority
                                    WHERE     (DocumentType = N'Tour Expenses') AND (Stage = @Stage) AND (Status = @Status)
                                    GROUP BY Ref, Status, Amount, Answer, Stage, SubmitID
                                    ORDER BY TDate, Ref";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {


                        cmd.Parameters.AddWithValue("@Stage", Stage);
                        cmd.Parameters.AddWithValue("@Status", "Pending");

                        cmd.CommandType = CommandType.Text;


                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            while (rdr.Read())
                            {
                                var myDetails = new ApprovalStages
                                {

                                    Ref = rdr["Ref"]?.ToString(),
                                    TDate = rdr["TDate"] != DBNull.Value ? Convert.ToDateTime(rdr["TDate"]) : DateTime.MinValue,
                                    Status = rdr["Status"]?.ToString(),
                                    Amount = rdr["Amount"] != DBNull.Value ? Convert.ToDouble(rdr["Amount"]) : 0,
                                    Answer = rdr["Answer"]?.ToString(),
                                    Stage = rdr["Stage"]?.ToString(),
                                    IssNo = rdr["IssNo"] != DBNull.Value ? Convert.ToInt32(rdr["IssNo"]) : 0,
                                    SubmitID = rdr["SubmitID"] != DBNull.Value ? Convert.ToInt32(rdr["SubmitID"]) : 0
                                };

                                listOfStage.Add(myDetails);
                            }
                        }
                    }
                }
                else {

                    string query = @"SELECT     Ref, MAX(TDate) AS TDate, Status, Amount, MAX(IssNo) AS IssNo, Answer, Stage, SubmitID
                                    FROM         dbo.vwApprovalAuthority
                                    WHERE     (DocumentType = N'Tour Expenses') AND (Stage = @Stage) AND (Status = @Status) AND (AppID = @AppID)
                                    GROUP BY Ref, Status, Amount, Answer, Stage, SubmitID
                                    ORDER BY TDate, Ref";

                      
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Stage", Stage);
                        cmd.Parameters.AddWithValue("@Status", "Pending");
                        cmd.Parameters.AddWithValue("@AppID", userID);


                        cmd.CommandType = CommandType.Text;
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            while (rdr.Read())
                            {
                                var myDetails = new ApprovalStages
                                {
                                    Ref = rdr["Ref"]?.ToString(),
                                    TDate = rdr["TDate"] != DBNull.Value ? Convert.ToDateTime(rdr["TDate"]) : DateTime.MinValue,
                                    Status = rdr["Status"]?.ToString(),
                                    Amount = rdr["Amount"] != DBNull.Value ? Convert.ToDouble(rdr["Amount"]) : 0,
                                    Answer = rdr["Answer"]?.ToString(),
                                    Stage = rdr["Stage"]?.ToString(),
                                    SubmitID = rdr["SubmitID"] != DBNull.Value ? Convert.ToInt32(rdr["SubmitID"]) : 0
                                };
                                listOfStage.Add(myDetails);
                            }
                        }
                    }
                }

               
            }

            return listOfStage;
        }



        public int FindUserId(string UserName)
        {
            int myUserID = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT     UserID  FROM   dbo.TBLCOM110070300  WHERE  (UserName =  @UserName)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserID = Convert.ToInt32(result);
                    }
                }
            }

            return myUserID;
        }







        public class TourExpensesLog
        {
            public string Ref { get; set; } = string.Empty;

            public string IssNo { get; set; } = string.Empty;

            public int AppID { get; set; } = 0;
            public int SubmitID { get; set; } = 0;

            public double? Amount { get; set; } = 0;

            public string Stages { get; set; } = string.Empty;

            public string Status { get; set; } = string.Empty;

            public string Answer { get; set; } = string.Empty;

            [DataType(DataType.MultilineText)]
            public string Remarks { get; set; } = string.Empty;
            public int StageSL { get; set; }
        }



      
        public async Task<IActionResult> OnPostSaveApproveStagesTaskAsync([FromBody] List<TourExpensesLog> model)
        {

            if (model == null || !model.Any())
                return BadRequest("No items received.");

            var username = HttpContext.Session.GetString("Username");
            var AppID = FindUserId(username);

            var myIss = FindTourIssueNumber(model.First().Ref);
            var userStage = FindUserStage(model.First().SubmitID, model.First().StageSL);

            if (model.First().Answer == "Rejected")
            {
                userStage = "Originator";
            }

                try
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        //1. Update existing records for the same Ref 

                        if (model.First().Answer == "Rejected")
                        {
                            string queryRejectLog = @"UPDATE comTourExpensesDetails SET Status = @Status, VchMode = @VchMode
                                                WHERE Ref = @Ref";
                            using (SqlCommand cmd = new SqlCommand(queryRejectLog, conn, transaction))
                            {
                                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = "Rejected";
                                cmd.Parameters.Add("@VchMode", SqlDbType.NVarChar).Value = "Open";
                                cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = (object?)model.First().Ref ?? DBNull.Value;
                                
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }
                            

                        //2. Update existing records for the same Ref and IssNo

                        string queryUpdate = @"UPDATE comTourExpensesLog SET Status = @Status
                                                WHERE Ref = @Ref AND IssNo = @IssNo";
                        using (SqlCommand cmd = new SqlCommand(queryUpdate, conn, transaction))
                        {
                            cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = (object?)model.First().Ref ?? DBNull.Value;
                            cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss;
                            if (model.First().Answer == "Approved")
                            {
                                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = "Approved";
                            }
                            else
                            {
                                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = "Rejected";
                            }
                                
                            await cmd.ExecuteNonQueryAsync();
                        }

                        //3. Execute the insert command
                         string queryInsert = @"INSERT INTO comTourExpensesLog (Ref, IssNo, AppID, SubmitID, Amount, Stages, Status, Answer, Remarks)
                         VALUES (@Ref, @IssNo, @AppID, @SubmitID, @Amount, @Stages, @Status, @Answer, @Remarks)";

                        using (SqlCommand cmd = new SqlCommand(queryInsert, conn, transaction))
                        {
                            foreach (var item in model)
                            {
                                cmd.Parameters.Clear();

                                cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = (object?)item.Ref ?? DBNull.Value;
                                cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss + 1;
                                cmd.Parameters.Add("@AppID", SqlDbType.Int).Value = AppID;
                                cmd.Parameters.Add("@SubmitID", SqlDbType.Int).Value = item.SubmitID;
                                cmd.Parameters.Add("@Amount", SqlDbType.Decimal).Value = (object?)item.Amount ?? DBNull.Value;

                                if (string.IsNullOrEmpty(userStage))
                                {
                                    cmd.Parameters.Add("@Stages", SqlDbType.NVarChar).Value = (object?)item.Stages ?? DBNull.Value;
                                    cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = "Close";
                                }
                                else
                                {
                                    cmd.Parameters.Add("@Stages", SqlDbType.NVarChar).Value = userStage;
                                    cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = "Pending";
                                }

                                cmd.Parameters.Add("@Answer", SqlDbType.NVarChar).Value = (object?)item.Answer ?? DBNull.Value;
                                cmd.Parameters.Add("@Remarks", SqlDbType.NVarChar).Value = (object?)item.Remarks ?? DBNull.Value;

                                await cmd.ExecuteNonQueryAsync();
                            }
                        }

                        //4. Update existing records for the same Ref 

                        if (string.IsNullOrEmpty(userStage))
                        {
                            string queryRejectLog = @"UPDATE comTourExpensesDetails SET VchMode = @VchMode, AccStatus = @AccStatus
                                                WHERE Ref = @Ref";
                            using (SqlCommand cmd = new SqlCommand(queryRejectLog, conn, transaction))
                            {
                                cmd.Parameters.Add("@VchMode", SqlDbType.NVarChar).Value = "Close";
                                cmd.Parameters.Add("@AccStatus", SqlDbType.NVarChar).Value = "Open";
                                cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = (object?)model.First().Ref ?? DBNull.Value;

                                await cmd.ExecuteNonQueryAsync();
                            }
                        }



                        await transaction.CommitAsync();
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




        public int FindTourIssueNumber(string reference)
        {
            int myIssueNo = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT MAX(IssNo) AS IssNo FROM comTourExpensesLog WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myIssueNo = Convert.ToInt32(result);
                    }
                }
            }

            return myIssueNo;
        }



        public string FindUserStage(int UserID, int SL)
        {
            string myUserStage = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     MIN(Stages) AS Stages
                                FROM         dbo.vwApprovalStages
                                WHERE     (DocumentType = N'Tour Expenses') AND (UserID = @UserID) AND (Auth <> N'None') AND (SL > @SL)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", UserID);
                    cmd.Parameters.AddWithValue("@SL", SL);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserStage = Convert.ToString(result);
                    }
                }
            }

            return myUserStage;
        }














    }



}