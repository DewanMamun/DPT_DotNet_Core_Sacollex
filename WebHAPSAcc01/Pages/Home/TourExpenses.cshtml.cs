using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using static System.Net.Mime.MediaTypeNames;
using System.Text.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Home
{
    public class TourExpensesModel : PageModel
    {
        private readonly ILogger<TourExpensesModel> _logger;
        private readonly IConfiguration _configuration;

        public TourExpensesModel(ILogger<TourExpensesModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }


        [BindProperty(SupportsGet = true)]
        public string MenuName { get; set; }

        public string User { get; set; }
        public List<UserModel> UserList { get; set; } = new();


        public class UserModel
        {
            public int UserID { get; set; }
            public string UserName { get; set; }
        }

        public List<TourAllowance> dailyAllowance { get; set; } = new();

        // Properties bound or exposed to the Razor Page view
        public List<ProductModel> Product { get; set; } = new();
        public List<BusinessModel> Business { get; set; } = new();
        public List<AreaZoneModel> areaZoneRef { get; set; } = new();
        public List<TourExpense> myTourExpVoucherRef { get; set; } = new();
        
        public string myRefTourExp { get; set; }
        public int myTourIssueNo { get; set; }
        public double myTourIDExpenses { get; set; }

        public IActionResult OnGet(string Ref, int vrSL)
        {
            // Check session for username
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToPage("/Login"); // Adjust path to your login page if needed
            }

            User = username;
            ViewData["User"] = username;

            Product= GetProducts();

            Business = LoadBusiness();

            DateTime myDate = DateTime.Now;
            var userLevel = FindUserLevel(username);
            dailyAllowance = GetTourAllowances(username);

            itemTourExpRelatedWith = LoadTourExpRelatedWith();

            if (!string.IsNullOrEmpty(Ref))
            {
                myTourExpVoucherRef = GetTourExpensesForEdit(Ref, vrSL);
            }
            else
            {
                string myVch_Tour_Ref = create_ref_tour_expenses(myDate, User);
                myRefTourExp = myVch_Tour_Ref;
                myTourIssueNo = FindTourIssueNumber(myVch_Tour_Ref);
                myTourIDExpenses = FindTourTotalIDExp(myVch_Tour_Ref);
            }

            return Page();
        }


        static string Incr(string text, int increment)
        {
            // Extract the numeric part at the end
            string numberPart = new string(text.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());

            // If no number found, just return text
            if (string.IsNullOrEmpty(numberPart))
                return text;

            // Extract prefix (non-numeric part)
            string prefix = text.Substring(0, text.Length - numberPart.Length);

            // Parse number and increment
            int number = int.Parse(numberPart);
            int newNumber = number + increment;

            // Keep same padding length
            string newNumberPart = newNumber.ToString(new string('0', numberPart.Length));

            // Return combined string
            return prefix + newNumberPart;
        }

        private string create_ref_tour_expenses(DateTime trnDate, string UserName)
        {
            var myYear = trnDate.ToString("yyyy");
            var myMonth = trnDate.ToString("MM");
            var myRef = UserName + "-" + myYear + "-" + myMonth + "-";
            var myDBRef = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();
                using (SqlCommand command = new SqlCommand(@"SELECT     MAX(Ref) AS Ref
                                                            FROM         dbo.comTourExpensesDetails
                                                            WHERE     (Ref LIKE '%' + @Ref + '%') AND (Status = N'Review' OR Status = N'Rejected')", con))
                {
                    command.Parameters.AddWithValue("@Ref", myRef);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                myDBRef = reader.GetString(0);
                            }
                        }
                    }
                }
            }

            string myRef_Tour = string.IsNullOrEmpty(myDBRef) ? myRef + "000" : myDBRef;

            // Make sure you have implemented the 'Incr' helper method somewhere in your project
            return Incr(myRef_Tour, 1);
        }


        public List<TourAllowance> GetTourAllowances(string userName)
        {
            var listOfVoucher = new List<TourAllowance>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query = @"SELECT     dbo.TBLCOM110070300.UserName, dbo.comDocumentTemplate.DA, dbo.comDocumentTemplate.Allowance
                                FROM         dbo.comDocumentTemplate INNER JOIN
                                                      dbo.TBLCOM110070300 ON dbo.comDocumentTemplate.UserID = dbo.TBLCOM110070300.UserID
                                WHERE     (dbo.TBLCOM110070300.UserName = @UserName)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserName", userName);

                    cmd.CommandType = CommandType.Text;

                    con.Open();
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var myDetails = new TourAllowance
                            {
                                UserLevel = rdr["UserName"].ToString(),
                                Allowances = Convert.ToInt64(rdr["Allowance"]),
                                DA = Convert.ToInt64(rdr["DA"])

                            };

                            listOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            //Print as JSON string (Very similar to JavaScript's console.log)
            var jsonString = JsonSerializer.Serialize(listOfVoucher);
            Console.WriteLine($"Allowances Data: {jsonString}");

            return listOfVoucher;

            
        }


        public List<TourExpense> GetTourExpensesForEdit(string Ref, int VrSL)
        {
            var listOfVoucher = new List<TourExpense>();

            string expID = FindTourExpID(Ref, VrSL).ToString();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query = "";

                if (expID == "1")
                {
                    query = @"SELECT dbo.TBLCOM110070300.UserName AS TourPerson, dbo.comTourExpensesDetails.ExpType, dbo.comTourExpensesDetails.VrSL, dbo.comTourExpensesDetails.Ref, 
                                  dbo.comTourExpensesDetails.TDate, dbo.comTourExpensesDetails.ModeType, dbo.comTourExpensesDetails.Description, dbo.comTourExpensesDetails.FrmDate, 
                                  dbo.comTourExpensesDetails.ToDate, dbo.comTourExpensesDetails.Amount, dbo.comTourExpensesDetails.Narrations, dbo.comTourExpensesDetails.Status, 
                                  dbo.comTourExpensesDetails.VchMode, dbo.comTourExpensesDetails.ImgName, dbo.comTourExpensesDetails.AccStatus, dbo.comTourExpensesDetails.ExpID, 
                                  dbo.comTourExpensesDetails.BusID, dbo.TBLSTC7000253766.Bus_Name, dbo.comTourExpensesDetails.ControlAccID, dbo.TBLACC110050500.AHead, dbo.comTourExpensesDetails.NewDLR, 
                                  dbo.comTourExpensesDetails.NewDLRAddress
                    FROM         dbo.comTourExpensesDetails INNER JOIN
                                  dbo.TBLCOM110070300 ON dbo.comTourExpensesDetails.UserID = dbo.TBLCOM110070300.UserID INNER JOIN
                                  dbo.TBLSTC7000253766 ON dbo.comTourExpensesDetails.BusID = dbo.TBLSTC7000253766.Bus_ID INNER JOIN
                                  dbo.TBLACC110050500 ON dbo.comTourExpensesDetails.ControlAccID = dbo.TBLACC110050500.SL
                    WHERE     (dbo.comTourExpensesDetails.Ref = @Ref) AND (dbo.comTourExpensesDetails.VrSL = @VrSL)";
                }
                else if (expID == "2")
                {
                    query = @"SELECT dbo.TBLCOM110070300.UserName AS TourPerson, dbo.comTourExpensesDetails.ExpType, dbo.comTourExpensesDetails.VrSL, dbo.comTourExpensesDetails.Ref, 
                                  dbo.comTourExpensesDetails.TDate, dbo.comTourExpensesDetails.ModeType, dbo.comTourExpensesDetails.Description, dbo.comTourExpensesDetails.FrmDate, 
                                  dbo.comTourExpensesDetails.ToDate, dbo.comTourExpensesDetails.Amount, dbo.comTourExpensesDetails.Narrations, dbo.comTourExpensesDetails.Status, 
                                  dbo.comTourExpensesDetails.VchMode, dbo.comTourExpensesDetails.ImgName, dbo.comTourExpensesDetails.AccStatus, dbo.comTourExpensesDetails.ExpID, 
                                  dbo.comTourExpensesDetails.BusID, dbo.TBLSTC7000253766.Bus_Name, dbo.comTourExpensesDetails.ControlAccID, dbo.comTourExpensesDetails.NewDLR, 
                                  dbo.comTourExpensesDetails.NewDLRAddress
                    FROM         dbo.comTourExpensesDetails INNER JOIN
                                  dbo.TBLCOM110070300 ON dbo.comTourExpensesDetails.UserID = dbo.TBLCOM110070300.UserID INNER JOIN
                                  dbo.TBLSTC7000253766 ON dbo.comTourExpensesDetails.BusID = dbo.TBLSTC7000253766.Bus_ID
                    WHERE     (dbo.comTourExpensesDetails.Ref = @Ref) AND (dbo.comTourExpensesDetails.VrSL = @VrSL)";
                }
                else
                {
                    query = @"SELECT dbo.TBLCOM110070300.UserName AS TourPerson, dbo.comTourExpensesDetails.ExpType, dbo.comTourExpensesDetails.VrSL, dbo.comTourExpensesDetails.Ref, 
                                    dbo.comTourExpensesDetails.TDate, dbo.comTourExpensesDetails.ModeType, dbo.comTourExpensesDetails.Description, dbo.comTourExpensesDetails.FrmDate, 
                                    dbo.comTourExpensesDetails.ToDate, dbo.comTourExpensesDetails.Amount, dbo.comTourExpensesDetails.Narrations, dbo.comTourExpensesDetails.Status, 
                                    dbo.comTourExpensesDetails.VchMode, dbo.comTourExpensesDetails.ImgName, dbo.comTourExpensesDetails.AccStatus, dbo.comTourExpensesDetails.ExpID, 
                                    dbo.comTourExpensesDetails.ControlAccID, dbo.comTourExpensesDetails.BusID, dbo.comTourExpensesDetails.NewDLR, dbo.comTourExpensesDetails.NewDLRAddress
                    FROM         dbo.comTourExpensesDetails INNER JOIN
                                    dbo.TBLCOM110070300 ON dbo.comTourExpensesDetails.UserID = dbo.TBLCOM110070300.UserID
                    WHERE     (dbo.comTourExpensesDetails.Ref = @Ref) AND (dbo.comTourExpensesDetails.VrSL = @VrSL)";
                }

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@VrSL", VrSL);
                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var myDetails = new TourExpense
                            {
                                TourPerson = rdr["TourPerson"]?.ToString(),
                                ExpType = rdr["ExpType"]?.ToString(),
                                VrSL = rdr["VrSL"] != DBNull.Value ? Convert.ToInt32(rdr["VrSL"]) : 0,
                                Ref = rdr["Ref"]?.ToString(),
                                TDate = rdr["TDate"] != DBNull.Value ? Convert.ToDateTime(rdr["TDate"]) : DateTime.MinValue,
                                ModeType = rdr["ModeType"]?.ToString(),
                                Description = rdr["Description"]?.ToString(),
                                FrmDate = rdr["FrmDate"] != DBNull.Value ? Convert.ToDateTime(rdr["FrmDate"]) : (DateTime?)null,
                                ToDate = rdr["ToDate"] != DBNull.Value ? Convert.ToDateTime(rdr["ToDate"]) : (DateTime?)null,
                                Amount = rdr["Amount"] != DBNull.Value ? Convert.ToDouble(rdr["Amount"]) : 0,
                                Narrations = rdr["Narrations"]?.ToString(),
                                Status = rdr["Status"]?.ToString(),
                                VchMode = rdr["VchMode"]?.ToString(),
                                ExpID = rdr["ExpID"] != DBNull.Value ? Convert.ToInt32(rdr["ExpID"]) : (int?)null,
                                BusID = rdr["BusID"] != DBNull.Value ? Convert.ToInt32(rdr["BusID"]) : (int?)null,
                                ControlAccID = rdr["ControlAccID"] != DBNull.Value ? Convert.ToInt32(rdr["ControlAccID"]) : (int?)null,
                                NewDLR = rdr["NewDLR"]?.ToString(),
                                NewDLRAddress = rdr["NewDLRAddress"]?.ToString()
                            };

                            // Safely assign conditional fields based on expID rules
                            if (expID == "1" || expID == "2")
                            {
                                myDetails.BusName = rdr["Bus_Name"]?.ToString();
                            }

                            if (expID == "1")
                            {
                                myDetails.ControlAcc = rdr["AHead"]?.ToString(); 
                            }

                            listOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            return listOfVoucher;
        }


        public int FindTourExpID(string Ref, int VrSL)
        {
            int myExpID = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string query = "SELECT ExpID FROM  dbo.comTourExpensesDetails  WHERE     (Ref = @Ref) AND (VrSL = @VrSL)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@VrSL", VrSL);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myExpID = Convert.ToInt32(result);
                    }
                }
            }

            return myExpID;
        }

        public int FindTourIssueNumber(string reference)
        {
            int myIssueNo = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string query = "SELECT MAX(IssNo) AS IssNo FROM TBLTOURVHSTAGE WHERE Ref = @Ref";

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

        public double FindTourTotalIDExp(string reference)
        {
            double myExp = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string query = "SELECT SUM(Amount) AS Amount FROM comTourExpensesDetails WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", reference);
                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myExp = Convert.ToDouble(result);
                    }
                }
            }

            return myExp;
        }

        public string FindUserSatage(int UserID)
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

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserSatge = Convert.ToString(result);
                    }
                }
            }

            return myUserSatge;
        }

        public string FindUserLevel(string UserName)
        {
            string myUserName = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT     UserLevel, UserName  FROM   dbo.TBLCOM110070300  WHERE  (UserName =  @UserName)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserName = Convert.ToString(result);
                    }
                }
            }

            return myUserName;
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




  
        public async Task<IActionResult> OnPostStoreTourExpensesAsync([FromForm] List<TourExpense> tourExpTravel, IFormFile? file, string editRef, DateTime trnDate, int my_VrSL)
        {
            if (tourExpTravel == null || tourExpTravel.Count == 0)
                return BadRequest("No expense data received.");

            var username = HttpContext.Session.GetString("Username");
            var userID = FindUserId(username); // Assuming you have a method to get user ID from username

            if (!string.IsNullOrEmpty(editRef))
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionString")))
                {
                    con.Open();
                    string query = "DELETE FROM comTourExpensesDetails WHERE (Ref = @Ref) AND (VrSL = @VrSL)";
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Ref", editRef);
                        cmd.Parameters.AddWithValue("@VrSL", my_VrSL);
                        cmd.ExecuteNonQuery();
                    }
                }

                var myImgFile = GetTourImgNameForEdit(editRef, my_VrSL);

                if (!string.IsNullOrEmpty(myImgFile))
                {
                    string filePath = Path.Combine(@"E:\HAPSUploads", myImgFile);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }
            }
            else
            {
                editRef = create_ref_tour_expenses(trnDate, username);
            }

            string myfileName = "";

            if (file != null && file.Length > 0)
            {
                string uploadPath = @"E:\HAPSUploads";
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                myfileName = fileName;
            }

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionString")))
            {
                conn.Open();

                int myVrSL = GetMaxVrSL(editRef) + 1;

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var model in tourExpTravel)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO comTourExpensesDetails
                                (UserID, ExpType, VrSL, Ref, TDate, ModeType, Description, FrmDate, ToDate, 
                                 Amount, Narrations, Status, VchMode, ImgName)
                                VALUES
                                (@UserID, @ExpType, @VrSL, @Ref, @TDate, @ModeType, @Description, @FrmDate, @ToDate,
                                 @Amount, @Narrations, @Status, @VchMode, @ImgName)", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@UserID", userID);
                                cmd.Parameters.AddWithValue("@ExpType", (object?)model.ExpType ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@VrSL", my_VrSL != 0 ? my_VrSL : myVrSL);
                                cmd.Parameters.AddWithValue("@Ref", (object?)editRef ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@TDate", (object?)model.TDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ModeType", (object?)model.ModeType ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Description", (object?)model.Description ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@FrmDate", (object?)model.FrmDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ToDate", (object?)model.ToDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Amount", model.Amount);
                                cmd.Parameters.AddWithValue("@Narrations", (object?)model.Narrations ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Status", "Pending");
                                cmd.Parameters.AddWithValue("@VchMode", "Open");
                                cmd.Parameters.AddWithValue("@ImgName", (object?)myfileName ?? DBNull.Value);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return new JsonResult(new { message = "Tour Expenses inserted successfully." });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return StatusCode(500, new { message = "Error inserting data.", error = ex.Message });
                    }
                }
            }
        }

        private string GetTourImgNameForEdit(string editRef, int my_VrSL)
        {
            string myImg = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionString")))
            {
                using (SqlCommand cmd = new SqlCommand(@"SELECT ImgName FROM dbo.comTourExpensesDetails WHERE (Ref = @Ref) AND (VrSL = @vrSL)", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", editRef);
                    cmd.Parameters.AddWithValue("@vrSL", my_VrSL);

                    con.Open();
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        myImg = Convert.ToString(result);
                    }
                }
            }

            return myImg;
        }

       




        private List<ProductModel> GetProducts()
        {
            var list = new List<ProductModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT   Bus_ID,   ProductName   FROM         dbo.TBLSTCPRODUCTS Order by ProductName", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new ProductModel
                        {
                            Bus_ID = rdr.GetInt32(0),
                            ProductName = rdr.GetString(1)
                        });
                    }
                }
            }
            return list;
        }


        public IActionResult OnGetLoadSchemes(string productName)
        {
            var list = new List<SchemeModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT dbo.TBLSTC7000252155.Scheme, dbo.TBLSTC7000207990.ProductName
                                            FROM dbo.TBLSTC7000252155 
                                            INNER JOIN dbo.TBLSTC7000207990 ON dbo.TBLSTC7000252155.ItemCode = dbo.TBLSTC7000207990.ItemCode
                                            WHERE (dbo.TBLSTC7000207990.ProductName = @productName) 
                                            ORDER BY dbo.TBLSTC7000207990.ProductName", conn))
                {
                    cmd.Parameters.AddWithValue("@productName", productName);
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            list.Add(new SchemeModel
                            {
                                // Fixed: Index 0 is the Scheme column
                                SchemeName = rdr.GetString(0)
                            });
                        }
                    }
                }
            }
            return new JsonResult(list);
        }


        public class BusinessModel
        {
            public int Id { get; set; } = 0;
            public String BusinessName { get; set; } = "";
        }

        private List<BusinessModel> LoadBusiness()
        {
            var list = new List<BusinessModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Bus_ID, Bus_Name
                                                        FROM         dbo.TBLSTC7000253766
                                                        ORDER BY Bus_Name", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new BusinessModel
                        {
                            Id= rdr.GetInt32(0),
                            BusinessName = rdr.GetString(1)
                        });
                    }
                }
            }
            return list;
        }




        public class CustomerModel
        {
            public int Id { get; set; } = 0;
            public String ControlAcc { get; set; } = "";


        }


        public IActionResult OnGetLoadCustomerControlAcc(string businessName)
        {
            var list = new List<CustomerModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT TOP (100) PERCENT dbo.TBLACC110050500.SL AS Id, dbo.TBLSTCBUYDETLS7.ControlAC
                                                        FROM         dbo.TBLSTCBUYDETLS7 INNER JOIN
                                                                              dbo.TBLSTC7000253766 ON dbo.TBLSTCBUYDETLS7.Bus_ID = dbo.TBLSTC7000253766.Bus_ID INNER JOIN
                                                                              dbo.TBLACC110050500 ON dbo.TBLSTCBUYDETLS7.ControlAC = dbo.TBLACC110050500.AHead
                                                        WHERE     (dbo.TBLSTC7000253766.Bus_Name = @BusName)
                                                        ORDER BY dbo.TBLSTCBUYDETLS7.ControlAC", conn))
                {
                    cmd.Parameters.AddWithValue("@BusName", businessName);
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            list.Add(new CustomerModel
                            {
                                // Fixed: Index 0 is the Scheme column
                                Id = rdr.IsDBNull(0) ? 0 : rdr.GetInt32(0),
                                ControlAcc = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1)
                            });
                        }
                    }
                }
            }
            return new JsonResult(list);
        }




        public class ComTourExpRelatedWithDto
        {
            public int? ExpID { get; set; }

            [StringLength(50)]
            public string? EditRef { get; set; }
            public int? EditVrSL { get; set; }

            [StringLength(50)]
            public string? Ref { get; set; }
            public int? VrSL { get; set; }

            public int? ControlAccID { get; set; }

            public int? BusID { get; set; }

            [StringLength(50)]
            public string? NewDLR { get; set; }

            [StringLength(100)]
            public string? NewDLAddress { get; set; }
        }

        public IActionResult OnPostSaveTourExpensesRelatedWith([FromBody] List<ComTourExpRelatedWithDto> model)
        {
            // Check if data was received correctly
            if (model == null || model.Count == 0)
            {
                return new JsonResult(new { success = false, message = "No data received." });
            }

            // Extract the first item from the array
            var data = model[0];

            // Determine VrSL if it's a new entry
            if (string.IsNullOrEmpty(data.EditRef) && data.EditVrSL == 0)
            {
                data.VrSL = GetMaxVrSL(data.Ref) + 1;
            }
            else
            {
                data.VrSL = data.EditVrSL;
            }



            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"
                        IF EXISTS (SELECT 1 FROM ComTourExpRelatedWith WHERE Ref = @Ref AND VrSL = @VrSL)
                            BEGIN
                                UPDATE ComTourExpRelatedWith
                                SET ExpID = @ExpID, ControlAccID = @ControlAccID, BusID = @BusID, NewDLR = @NewDLR, NewDLAddress = @NewDLAddress
                                WHERE Ref = @Ref AND VrSL = @VrSL
                            END
                        ELSE
                            BEGIN
                                INSERT INTO ComTourExpRelatedWith (ExpID, Ref, VrSL, ControlAccID, BusID, NewDLR, NewDLAddress)
                                VALUES (@ExpID, @Ref, @VrSL, @ControlAccID, @BusID, @NewDLR, @NewDLAddress)
                            END";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@ExpID", SqlDbType.Int).Value = data.ExpID;
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = data.Ref;
                    cmd.Parameters.Add("@VrSL", SqlDbType.Int).Value = data.VrSL;
                    cmd.Parameters.Add("@ControlAccID", SqlDbType.Int).Value = data.ControlAccID;
                    cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = data.BusID;
                    cmd.Parameters.Add("@NewDLR", SqlDbType.NChar).Value = data.NewDLR;
                    cmd.Parameters.Add("@NewDLAddress", SqlDbType.NChar).Value = data.NewDLAddress;
                  

                    cmd.ExecuteNonQuery();
                }
            }

       

            return new JsonResult(new { success = true, message = "Documents submitted successfully !!" });
        }


        // Helper method to get the maximum VrSL for a given Ref
        private int GetMaxVrSL(string Ref)
        {
            int vrSL = 0;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();
                using (SqlCommand command = new SqlCommand("SELECT MAX(vrSL) AS Id FROM dbo.comTourExpensesDetails WHERE (Ref=@Ref)", con))
                {
                    command.Parameters.AddWithValue("@Ref", Ref);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                vrSL = reader.GetInt32(0);
                            }
                        }
                    }
                }
            }

            return vrSL;
        }




        public class TourExpRelatedWith
        {
            public int ExpID { get; set; }
            public string ExpDetails { get; set; }
        }

        public List<TourExpRelatedWith> itemTourExpRelatedWith { get; set; } = new();


        private List<TourExpRelatedWith> LoadTourExpRelatedWith()
        {
            var list = new List<TourExpRelatedWith>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT  TOP (100) PERCENT ExpID, ExpDetails   FROM    dbo.comTourExpRelatedWith   ORDER BY ExpID", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new TourExpRelatedWith
                        {
                            ExpID = rdr.GetInt32(0),
                            ExpDetails = rdr.GetString(1)
                        });
                    }
                }
            }
            return list;
        }














    }
}