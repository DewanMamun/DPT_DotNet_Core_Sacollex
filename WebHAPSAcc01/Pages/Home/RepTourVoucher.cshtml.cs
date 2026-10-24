using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Home
{
    
    public class RepTourVoucherModel : PageModel
    {
        private readonly ILogger<RepTourVoucherModel> _logger;
        private readonly IConfiguration _configuration;

        public RepTourVoucherModel(ILogger<RepTourVoucherModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }


        public string User { get; set; }

        public List<ApprovalTaskItem> TaskList { get; set; } = new();

        public class ApprovalTaskItem
        {
            public string Stages { get; set; }
            public string StagesName { get; set; }
        }

        public void OnGetAsync(string Ref)
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            User = username;
            ViewData["User"] = username;


            myCompany = LoadComapnyInfo();
            myTourExpVoucher = GetTourExpVoucherDetails(Ref);

            // 3. Load approval stages for the first task if available
            if (TaskList.Count > 0)
            {
                var firstTask = TaskList[0];
                myApprovalStage = LoadApprovalStage(firstTask.Stages);
            }



        }


        public List<CompanyInfo> myCompany { get; set; } = new();
        public class CompanyInfo
        {
       
            public String ComName { get; set; }
            [Required]
            public String Address1 { get; set; }
            public String Address2 { get; set; }
          
           

        }


        public List<CompanyInfo> LoadComapnyInfo()
        {
            List<CompanyInfo> ListOfComapny = new List<CompanyInfo>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT  ComName, Address1,Address2 FROM dbo.TBLCOM110070000", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    CompanyInfo myCompany = new CompanyInfo();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myCompany.ComName = rdr["ComName"].ToString();
                    myCompany.Address1 = rdr["Address1"].ToString();
                    myCompany.Address2 = rdr["Address2"].ToString();



                    ListOfComapny.Add(myCompany);
                }
                con.Close();

            }

            return ListOfComapny;

        }


        public List<TourExpense> myTourExpVoucher { get; set; } = new();

        public List<TourExpense> GetTourExpVoucherDetails(string Ref)
        {


            List<TourExpense> ListOfData = new List<TourExpense>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("uspTourExpVoucher", con);


                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();


                while (rdr.Read())
                {
                    TourExpense MyData = new TourExpense();

                    MyData.TourPerson = rdr["UserName"]?.ToString();
                    MyData.ExpType = rdr["ExpType"]?.ToString();
                    MyData.VrSL = rdr["VrSL"] != DBNull.Value ? Convert.ToInt32(rdr["VrSL"]) : 0;
                    MyData.Ref = rdr["Ref"]?.ToString();
                    MyData.TDate = Convert.ToDateTime(rdr["TDate"]);
                    MyData.ModeType = rdr["ModeType"]?.ToString();
                    MyData.Description = rdr["Description"]?.ToString();
                    MyData.FrmDate = rdr["FrmDate"] != DBNull.Value ? Convert.ToDateTime(rdr["FrmDate"]) : (DateTime?)null;
                    MyData.ToDate = rdr["ToDate"] != DBNull.Value ? Convert.ToDateTime(rdr["ToDate"]) : (DateTime?)null;
                    MyData.Amount = rdr["Amount"] != DBNull.Value ? Convert.ToDouble(rdr["Amount"]) : 0;
                    MyData.Narrations = rdr["Narrations"]?.ToString();
                    MyData.Status = rdr["Status"]?.ToString();
                    MyData.ImgName = rdr["ImgName"]?.ToString();
                    MyData.ExpDetails = rdr["ExpDetails"]?.ToString();
                    MyData.BusName = rdr["Business"]?.ToString();
                    MyData.ControlAcc = rdr["Customer"]?.ToString();
                    MyData.NewDLR = rdr["NewDLR"]?.ToString();
                    MyData.NewDLRAddress = rdr["NewDLRAddress"]?.ToString();

                    ListOfData.Add(MyData);
                }


                con.Close();

            }

            return ListOfData;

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

                if (username == "Admin")
                {
                    string query = @"SELECT     Ref, TDate, Status, Amount, MAX(IssNo) AS IssNo, Answer, Stage, SubmitID
                                FROM         dbo.vwApprovalAuthority
                                WHERE     (DocumentType = N'Tour Expenses') AND (Stage = @Stage) AND (Status = @Status)
                                GROUP BY Ref, TDate, Status, Amount, Answer, Stage, SubmitID";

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
                else
                {

                    string query = @"SELECT     Ref, TDate, Status, Amount, MAX(IssNo) AS IssNo, Answer, Stage, SubmitID
                                FROM         dbo.vwApprovalAuthority
                                WHERE     (DocumentType = N'Tour Expenses') AND (Stage = @Stage) AND (AppID = @AppID) AND (Status = @Status)
                                GROUP BY Ref, TDate, Status, Amount, Answer, Stage, SubmitID";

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

            public int IssNo { get; set; } = 0;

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
