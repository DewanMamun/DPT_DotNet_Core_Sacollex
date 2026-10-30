using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Home
{
    public class TourExpensesListModel : PageModel
    {
        private readonly ILogger<TourExpensesListModel> _logger;
        private readonly IConfiguration _configuration;

        public TourExpensesListModel(ILogger<TourExpensesListModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

     

        public string User { get; set; }
        public List<UserModel> UserList { get; set; } = new();

        public List<TourExpense> myTourExplList { get; set; } = new();

        public class UserModel
        {
            public int UserID { get; set; }
            public string UserName { get; set; }
        }

        public IActionResult OnGet(DateTime myOpDate, DateTime myClDate)
        {
            // Check session for username
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToPage("/Login"); // Adjust path to your login page if needed
            }

            User = username;
            ViewData["User"] = username;

            if (myOpDate == DateTime.MinValue)
            {
                myOpDate = DateTime.Today;
            }

            if (myClDate == DateTime.MinValue)
            {
                myClDate = DateTime.Today;
            }

            myTourExplList = GetTourExpensesList(myOpDate, myClDate, username);

            return Page();
        }

        public List<TourExpense> GetTourExpensesList(DateTime OpDate, DateTime ClDate, string UserName)
        {
            List<TourExpense> listOfVoucher = new List<TourExpense>();

            

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query;

                if (UserName == "Admin")
                {
                    //query = @"SELECT TourPerson, Ref, TDate, Amount, Status, VchMode
                    //          FROM dbo.vwTourExpensesVoucher
                    //          WHERE (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))";

                    query = @"SELECT TourPerson, Ref, TDate, Amount, Status, VchMode
                              FROM dbo.vwTourExpensesVoucher";
                }
                else
                {
                    //query = @"SELECT TourPerson, Ref, TDate, Amount, Status, VchMode
                    //          FROM dbo.vwTourExpensesVoucher
                    //          WHERE (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) 
                    //            AND (TourPerson = @UserName)";

                    query = @"SELECT TourPerson, Ref, TDate, Amount, Status, VchMode
                              FROM dbo.vwTourExpensesVoucher
                              WHERE (TourPerson = @UserName)";
                }

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@OpDate", OpDate);
                    cmd.Parameters.AddWithValue("@ClDate", ClDate);

                    if (UserName != "Admin")
                    {
                        cmd.Parameters.AddWithValue("@UserName", UserName);
                    }

                    cmd.CommandType = CommandType.Text;
                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            TourExpense myDetails = new TourExpense
                            {
                                TourPerson = rdr["TourPerson"]?.ToString(),
                                Ref = rdr["Ref"]?.ToString(),
                                TDate = rdr["TDate"] != DBNull.Value ? Convert.ToDateTime(rdr["TDate"]) : DateTime.MinValue,
                                Amount = rdr["Amount"] != DBNull.Value ? Convert.ToInt64(rdr["Amount"]) : 0,
                                Status = rdr["Status"]?.ToString(),
                                VchMode = rdr["VchMode"]?.ToString()
                            };

                            listOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            return listOfVoucher;
        }

        // Changed to OnPost naming convention for Razor Page handlers
        public IActionResult OnPostDeleteTourExpVoucher(string Ref, int my_VrSL)
        {
            string? fileName = null;
            
           
            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                // 1. Get image name for the record
                using (SqlCommand cmd = new SqlCommand("SELECT ImgName FROM comTourExpensesDetails WHERE Ref = @Ref AND VrSL = @VrSL", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@VrSL", my_VrSL);

                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        fileName = result.ToString();
                    }
                }

                // 2. Delete record from DB
                using (SqlCommand cmd = new SqlCommand("DELETE FROM comTourExpensesDetails WHERE Ref = @Ref AND VrSL = @VrSL", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@VrSL", my_VrSL);

                    cmd.ExecuteNonQuery();
                }

               
            }

            // 3. Delete the file from folder if exists
            if (!string.IsNullOrEmpty(fileName))
            {
                string filePath = Path.Combine(@"E:\HAPSUploads", fileName);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            TempData["MsgSuccess"] = "Item has been deleted successfully !!";

            // Razor Pages redirection
            return RedirectToPage();
        }

        // Page Handler for fetching serial numbers via AJAX
        public JsonResult OnGetTourVrSLFroEdit(string Ref)
        {
            List<TourExpense> listOfVoucher = new List<TourExpense>();
              
            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT VrSL FROM dbo.comTourExpensesDetails WHERE Ref = @Ref", con);
                cmd.Parameters.AddWithValue("@Ref", Ref);
                con.Open();

                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        listOfVoucher.Add(new TourExpense
                        {
                            VrSL = Convert.ToInt32(rdr["VrSL"])
                        });
                    }
                }
            }

            return new JsonResult(listOfVoucher);
        }


        public class TourExpenseDto
        {
            public string Ref { get; set; }
            public int IssNo { get; set; }
            public decimal Amount { get; set; }
            public string Status { get; set; }
            public string Remarks { get; set; }
        }

      
        public IActionResult OnPostSaveDataToTourApprovalStagesPending([FromBody] List<TourExpenseDto> model)
        {
            // Check if data was received correctly
            if (model == null || model.Count == 0)
            {
                return new JsonResult(new { success = false, message = "No data received." });
            }

            // Extract the first item from the array
            var data = model[0];

            var username = HttpContext.Session.GetString("Username");
            var userID = FindUserId(username);

            string userStage = null;

            if (model.First().Status == "Pending")
            {
                userStage = FindUserSatagePending(userID, data.Ref);
            }else
            {
                userStage = FindUserSatageRejected(userID, data.Ref);
            }


            if (userStage == null)
            {
                return new JsonResult(new { success = false, message = "Approval matrix not found for user." });
            }

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"INSERT INTO comTourExpensesLog
                        (Ref, IssNo, AppID, SubmitID, Amount, Stages, Status, Answer, Remarks)
                        VALUES (@Ref, @IssNo, @AppID, @SubmitID, @Amount, @Stages, @Status, @Answer, @Remarks)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = data.Ref;
                    cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = data.IssNo + 1;
                    cmd.Parameters.Add("@AppID", SqlDbType.Int).Value = userID;
                    cmd.Parameters.Add("@SubmitID", SqlDbType.Int).Value = userID;
                    cmd.Parameters.Add("@Amount", SqlDbType.Decimal).Value = data.Amount;
                    cmd.Parameters.Add("@Stages", SqlDbType.NChar).Value = userStage;
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Pending";
                    cmd.Parameters.Add("@Answer", SqlDbType.NChar).Value = "Submit";
                    cmd.Parameters.Add("@Remarks", SqlDbType.NChar).Value = data.Remarks ?? (object)DBNull.Value;

                    cmd.ExecuteNonQuery();
                }
            }

            UpdateTourVoucherModeToClose(data.Ref);

            return new JsonResult(new { success = true, message = "Documents submitted successfully !!" });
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


        public string FindUserSatagePending(int UserID, string Ref)
        {
            string myUserSatge = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     MIN(Stages) AS Stages
                                FROM         dbo.vwApprovalStages
                                WHERE     (DocumentType = N'Tour Expenses') AND (UserID = @UserID) AND (Auth <> N'None')";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", UserID);
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserSatge = Convert.ToString(result);
                    }
                }
            }

            return myUserSatge;
        }

        public string FindUserSatageRejected(int UserID, string Ref)
        {
            string myUserSatge = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     MAX(Stages) AS Stages
                                FROM         dbo.comTourExpensesLog
                                WHERE     (Stages <> N'Originator') AND (Ref = @Ref) AND (SubmitID = @UserID)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", UserID);
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserSatge = Convert.ToString(result);
                    }
                }
            }

            return myUserSatge;
        }



        public void UpdateTourVoucherModeToClose(string reference)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "UPDATE comTourExpensesDetails SET VchMode = @VchMode, Status = @Status WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Set Status = NULL
                    cmd.Parameters.Add("@VchMode", SqlDbType.NChar).Value = "Close";
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Review";

                    // Use parameterized query for safety
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    cmd.ExecuteNonQuery();
                }
            }
        }







    }
}