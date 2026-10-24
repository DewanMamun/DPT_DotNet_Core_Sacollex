using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Home
{
    public class RepApprovedDocListModel : PageModel
    {

        private readonly ILogger<RepApprovedDocListModel> _logger;
        private readonly IConfiguration _configuration;

        public RepApprovedDocListModel(ILogger<RepApprovedDocListModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }


        public string User { get; set; }
        public List<UserModel> UserList { get; set; } = new();

     

        public class UserModel
        {
            public int UserID { get; set; }
            public string UserName { get; set; }
        }

        public List<TourExpense> myApprovedDoclList { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(DateTime myOpDate, DateTime myClDate)
        {
            // Check session for username
            var username = HttpContext.Session.GetString("Username");

            if (string.IsNullOrEmpty(username))
            {
                // Handle missing session if necessary (e.g., redirect to login)
                return RedirectToPage("/Account/Login");
            }

            myApprovedDoclList = GetApprovedDocumentsList(myOpDate, myClDate, username);

            return Page();
        }





        public List<TourExpense> GetApprovedDocumentsList(DateTime OpDate, DateTime ClDate, string UserName)
        {
            List<TourExpense> ListOfVoucher = new List<TourExpense>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {




                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.comTourExpensesLog.Ref, dbo.comTourExpensesLog.IssNo, dbo.comTourExpensesLog.AppID, dbo.TBLCOM110070300.UserName, dbo.comTourExpensesLog.Amount, 
                                                          dbo.comTourExpensesLog.Stages, dbo.comTourExpensesLog.Status, dbo.comTourExpensesLog.Answer, dbo.comTourExpensesLog.Remarks, dbo.comTourExpensesLog.CreatedAt
                                                FROM         dbo.comTourExpensesLog INNER JOIN
                                                                      dbo.TBLCOM110070300 ON dbo.comTourExpensesLog.AppID = dbo.TBLCOM110070300.UserID
                                                WHERE     (dbo.comTourExpensesLog.Answer <> N'Submit') AND (dbo.comTourExpensesLog.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (dbo.comTourExpensesLog.CreatedAt < DATEADD(DAY, 1, 
                                                                      CONVERT(DATETIME, @ClDate, 102))) AND (dbo.TBLCOM110070300.UserName = @UserName)", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);
                cmd.Parameters.AddWithValue("@UserName", UserName);

                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    TourExpense myDetails = new TourExpense();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["CreatedAt"]);
                    myDetails.UserName = rdr["UserName"].ToString();
                    myDetails.Stages = rdr["Stages"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Answer = rdr["Answer"].ToString();
                    //myDetails.Status = rdr["Status"].ToString();
                    myDetails.Remarks = rdr["Remarks"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }


            return ListOfVoucher;

        }











    }
}
