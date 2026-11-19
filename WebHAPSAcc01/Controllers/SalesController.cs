using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics.Contracts;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Intrinsics.Arm;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using WebHAPSAcc01.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace WebHAPSAcc01.Controllers
{

    public class SalesController : Controller
    {







        private string myUnit = string.Empty;

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<SalesController> _logger;
        private readonly IConfiguration _configuration;

        public SalesController(
            IWebHostEnvironment env,
            ILogger<SalesController> logger,
            IConfiguration configuration)
        {
            _env = env;
            _logger = logger;
            _configuration = configuration;
        }







        //static string Incr(string text, int increment)
        //{
        //    int i = Int32.Parse(new string(text.Reverse().TakeWhile(n => Char.IsNumber(n)).Reverse().ToArray()));
        //    string name = text.Substring(0, text.Length - i.ToString().Length);
        //    return name + (i + increment);
        //}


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



        //***************************************************//
        //******* 1- Sales Order Page  ********//
        //***************************************************//


        [HttpGet("Sales/SalesOrder")]
        public IActionResult SalesOrder(string Ref)
        {

            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****

            DateTime myDate = DateTime.Now;

            string myVch_SO = create_ref_sales_order(myDate);



            if (!string.IsNullOrEmpty(Ref))
            {

                var model = new SalesOrderPageModel
                {
                    Branches = GetBranches(),
                    Product = GetProducts(),
					Transport = GetTransport(),
					//ControlAcc = GetControlAcc()
					areaZoneRef = GetAreaZoneRef(),
                    myReferance_SO = Ref,
                    mySOVoucherDetails = GetVoucherDetails(Ref),
                    myProductEdit = GetProductForEdit(Ref),
                };

                return View(model);
            }
            else
            {

                var model = new SalesOrderPageModel
                {
                    Branches = GetBranches(),
                    Product = GetProducts(),
					Transport = GetTransport(),
					//ControlAcc = GetControlAcc()
					areaZoneRef = GetAreaZoneRef(),
                    myReferance_SO = myVch_SO
                };

                return View(model);
            }



        }


        public JsonResult OnGetLoadItems(string Ref)
        {
            var items = new List<ProductEditModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();


                // First SQL Query is for load data equal to Ref

                string sql = @"SELECT     Ref, ItemCode, ItemName, Qty, Rate, Discount, Amount
                            FROM         dbo.TBLSTC7000253755
                            WHERE     (Ref = @Ref)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    // ✅ Add parameter
                    cmd.Parameters.AddWithValue("@Ref", Ref);


                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new ProductEditModel
                            {
                                ItemCode = reader["ItemCode"].ToString(),
                                ItemTrace = reader["ItemName"].ToString(),
                                ItemName = reader["ItemCode"].ToString() + " : " + reader["ItemName"].ToString(),
                                Qty = Convert.ToInt32(reader["Qty"]),
                                Rate = Convert.ToDecimal(reader["Rate"]),
                                Discount = Convert.ToDecimal(reader["Discount"]),
                                TotalDiscount = Convert.ToDecimal(reader["Discount"]) * Convert.ToDecimal(reader["Qty"]),
                                Amount = Convert.ToDecimal(reader["Amount"])
                            });
                        }
                    }
                }





            }

            return new JsonResult(items);
        }


        public JsonResult OnGetLoadItemsXX(string Ref, string itemName)
        {
            var items = new List<ProductEditModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string sql = @"SELECT     dbo.TBLSTC7000253755.ComID, dbo.TBLSTC7000253755.IssNo, dbo.TBLSTC7000253755.IssStages, dbo.TBLSTC7000253755.BrID, dbo.TBLACC110050250.BrName, 
                                                  dbo.TBLSTC7000253755.VrType, dbo.TBLSTC7000253755.VrSL, dbo.TBLSTC7000253755.TDate, dbo.TBLSTC7000253755.Ref, dbo.TBLSTC7000253755.ItemCode, 
                                                  dbo.TBLSTC7000253755.ItemName, dbo.TBLSTC7000253755.Qty, dbo.TBLSTC7000253755.Rate, dbo.TBLSTC7000253755.Discount, dbo.TBLSTC7000253755.Amount, 
                                                  dbo.TBLSTC7000253755.SDPer, dbo.TBLSTC7000253755.SD, dbo.TBLSTC7000253755.VATPer, dbo.TBLSTC7000253755.VAT, dbo.TBLSTC7000253755.GrossDiscount, dbo.TBLSTC7000253755.AIT, 
                                                  dbo.TBLSTC7000253755.RemarksDO, dbo.TBLSTC7000253755.RemarksApp, dbo.TBLSTC7000253755.StatusDO, dbo.TBLSTC7000253755.ActiveMode, dbo.TBLSTC7000253755.StatusDC, 
                                                  dbo.TBLSTC7000253755.RefDO, dbo.TBLSTC7000253755.RemarksDC, dbo.TBLSTC7000253755.CustID, dbo.TBLSTC7000253755.UserName, dbo.TBLSTC7000253755.Destination, 
                                                  dbo.TBLSTC7000253755.VechileNo, dbo.TBLSTC7000253755.ContactNo, dbo.TBLSTC7000253755.SalesType, dbo.TBLSTC7000253755.PayMode, dbo.TBLSTC7000253755.ChNo, 
                                                  dbo.TBLSTC7000253755.ChDate, dbo.TBLSTC7000253755.BName, dbo.TBLSTC7000253755.SrID
                                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                        dbo.TBLACC110050250 ON dbo.TBLSTC7000253755.BrID = dbo.TBLACC110050250.BrID
                                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref) AND (dbo.TBLSTC7000253755.ItemName = @ItemName)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    // ✅ Add parameter
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@ItemName", itemName);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new ProductEditModel
                            {
                                ItemName = reader["ItemName"].ToString(),
                                Qty = Convert.ToInt32(reader["Qty"]),
                                Rate = Convert.ToDecimal(reader["Rate"]),
                                Discount = Convert.ToDecimal(reader["Discount"]),
                                TotalDiscount = Convert.ToDecimal(reader["Discount"]) * Convert.ToDecimal(reader["Qty"]),
                                Amount = Convert.ToDecimal(reader["Amount"])
                            });
                        }
                    }
                }
            }

            return new JsonResult(items);
        }



        private string GetProductForEdit(string Ref)
        {
            string product = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand(@"
                SELECT dbo.TBLSTC7000207990.ProductName
                FROM dbo.TBLSTC7000253755 
                INNER JOIN dbo.TBLSTC7000207990 
                    ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode
                WHERE dbo.TBLSTC7000253755.Ref = @Ref", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);

                    con.Open();
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        product = Convert.ToString(result);
                    }
                }
            }

            return product;
        }



        public List<SalesOrderCreateModel> GetVoucherDetails(string Ref)
        {
            List<SalesOrderCreateModel> VoucherDetails = new List<SalesOrderCreateModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.TBLSTC7000253755.ComID, dbo.TBLSTC7000253755.IssNo, dbo.TBLSTC7000253755.IssStages, dbo.TBLSTC7000253755.BrID, dbo.TBLACC110050250.BrName, 
                                                                      dbo.TBLSTC7000253755.VrType, dbo.TBLSTC7000253755.VrSL, dbo.TBLSTC7000253755.TDate, dbo.TBLSTC7000253755.Ref, dbo.TBLSTC7000253755.ItemCode, 
                                                                      dbo.TBLSTC7000253755.ItemName, dbo.TBLSTC7000253755.Qty, dbo.TBLSTC7000253755.Rate, dbo.TBLSTC7000253755.Discount, dbo.TBLSTC7000253755.Amount, 
                                                                      dbo.TBLSTC7000253755.SDPer, dbo.TBLSTC7000253755.SD, dbo.TBLSTC7000253755.VATPer, dbo.TBLSTC7000253755.VAT, dbo.TBLSTC7000253755.GrossDiscount, dbo.TBLSTC7000253755.AIT, 
                                                                      dbo.TBLSTC7000253755.RemarksDO, dbo.TBLSTC7000253755.RemarksApp, dbo.TBLSTC7000253755.StatusDO, dbo.TBLSTC7000253755.ActiveMode, dbo.TBLSTC7000253755.StatusDC, 
                                                                      dbo.TBLSTC7000253755.RefDO, dbo.TBLSTC7000253755.RemarksDC, dbo.TBLSTC7000253755.CustID, dbo.TBLSTC7000253755.UserName, dbo.TBLSTC7000253755.Destination, 
                                                                      dbo.TBLSTC7000253755.VechileNo, dbo.TBLSTC7000253755.ContactNo, dbo.TBLSTC7000253755.SalesType, dbo.TBLSTC7000253755.PayMode, dbo.TBLSTC7000253755.ChNo, 
                                                                      dbo.TBLSTC7000253755.ChDate, dbo.TBLSTC7000253755.BName, dbo.TBLSTC7000253755.SrID, dbo.TBLSTC7000253755.PayDate, dbo.TBLSTC7000253755.PayAmount, 
                                                                      dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCBUYDETLS7.ControlAC
                                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                      dbo.TBLACC110050250 ON dbo.TBLSTC7000253755.BrID = dbo.TBLACC110050250.BrID INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTC7000253755.CustID = dbo.TBLSTCBUYDETLS7.CustID
                                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)", con);

                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);



                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderCreateModel myDetails = new SalesOrderCreateModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.VrType = rdr["VrType"].ToString();
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.BrID = Convert.ToInt32(rdr["BrID"]);
                    myDetails.BrName = rdr["BrName"].ToString();

                    myDetails.ItemCode = rdr["ItemCode"].ToString();
                    myDetails.ItemName = rdr["ItemName"].ToString();

                    myDetails.Qty = Convert.ToInt64(rdr["Qty"]);
                    myDetails.Rate = Convert.ToInt64(rdr["Rate"]);
                    myDetails.Discount = Convert.ToInt64(rdr["Discount"]);
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.GrossDiscount = Convert.ToInt64(rdr["GrossDiscount"]);

                    myDetails.VechileNo = rdr["VechileNo"].ToString();
                    myDetails.PayMode = rdr["PayMode"].ToString();
                    myDetails.PayDate = Convert.ToDateTime(rdr["PayDate"]);
                    myDetails.RemarksDC = rdr["RemarksDC"].ToString();

                    myDetails.CustID = rdr["CustID"].ToString();
                    myDetails.ControlAC = rdr["ControlAC"].ToString();

                    VoucherDetails.Add(myDetails);
                }
                con.Close();

            }

            return VoucherDetails;

        }


        private string get_sales_person_id()
        {

            var mySalesPersonID = "";
            var username = HttpContext.Session.GetString("Username");


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand(@"SELECT     SrID, SrName
                                                            FROM         dbo.TBLSTC7000253622
                                                            WHERE     (SrName = @UserName)", con))
                {
                    command.Parameters.AddWithValue("@UserName", username);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {

                            mySalesPersonID = reader.GetString(0);
                        }


                    }

                }

                con.Close();

            }




            return mySalesPersonID;

        }


        private string create_ref_sales_order(DateTime trnDate)
        {
            string prefix = $"SO-{trnDate:yyyy}/{trnDate:MM}-";
            string newRef = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlTransaction tran = con.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        int nextNumber = 1;

                        using (SqlCommand cmd = new SqlCommand(@"SELECT ISNULL(MAX(CAST(RIGHT(Ref, LEN(Ref) - LEN(@prefix)) AS INT)), 0) + 1
                                                                FROM dbo.TBLSTC7000253755 WITH (UPDLOCK, HOLDLOCK)
                                                                 WHERE Ref LIKE @prefix + '%'
                                                                ", con, tran))
                        {
                            cmd.Parameters.AddWithValue("@prefix", prefix);

                            var result = cmd.ExecuteScalar();
                            nextNumber = Convert.ToInt32(result);
                        }

                        // Format with leading zeros (adjust padding as needed)
                        string numberPart = nextNumber.ToString("D3");

                        newRef = prefix + numberPart;

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }

            return newRef;
        }

        private string create_ref_sales_orderXX(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_SO = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yyyy}";
                myMonth = $"{trnDate:MM}";
                myRef = "SO-" + myYear + "/" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM  dbo.TBLSTC7000253755  WHERE Ref LIKE '%' + @Ref + '%'", con))
                {
                    command.Parameters.AddWithValue("@Ref", myRef);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            //accID = reader.GetInt32(0);
                            myDBRef = reader.GetString(0);
                        }


                    }

                }

                con.Close();

            }


            if (string.IsNullOrEmpty(myDBRef))
            {
                myRef_SO = myRef + "000";
            }
            else
            {
                myRef_SO = myDBRef;
            }


            return Incr(myRef_SO, 1);

        }



        private List<AreaZoneModel> GetAreaZoneRef()
        {
            var list = new List<AreaZoneModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT DISTINCT Ref  FROM  dbo.TBLSTCAREAALLO Where Status = 'Yes'", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new AreaZoneModel
                        {

                            AreaRef = rdr.GetString(0)
                        });
                    }
                }
            }
            return list;
        }



        private List<BranchModel> GetBranches()
        {
            var username = HttpContext.Session.GetString("Username");

            var list = new List<BranchModel>();

            if (username == "Admin")
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT  TOP (100) PERCENT BrID, BrName   FROM   TBLACC110050250 ORDER BY BrName", conn))
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            list.Add(new BranchModel
                            {
                                BrID = rdr.GetInt32(0),
                                BrName = rdr.GetString(1)
                            });
                        }
                    }
                }
            }
            else
            {


                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT     dbo.TBLCOM110070105.Id, dbo.TBLACC110050250.BrName, dbo.TBLCOM110070105.UserName, dbo.TBLCOM110070105.ModuleName
                                                    FROM         dbo.TBLCOM110070105 INNER JOIN
                                                                          dbo.TBLACC110050250 ON dbo.TBLCOM110070105.Id = dbo.TBLACC110050250.BrID
                                                    WHERE     (dbo.TBLCOM110070105.UserName = @UserName) AND (dbo.TBLCOM110070105.ModuleName = N'Branch')", conn);

                    cmd.Parameters.AddWithValue("@UserName", username);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        list.Add(new BranchModel
                        {
                            BrID = reader.GetInt32(0),
                            BrName = reader.GetString(1)
                        });
                    }



                }


            }


            return list;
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

		private List<TransportModel> GetTransport()
		{
			var list = new List<TransportModel>();
			using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				conn.Open();
				using (SqlCommand cmd = new SqlCommand(@"SELECT     TrnID, TrnName, TrnAddress, TrnContact
                                                        FROM         dbo.TBLCOMTRNPORT Order by TrnName", conn))
				using (SqlDataReader rdr = cmd.ExecuteReader())
				{
					while (rdr.Read())
					{
						list.Add(new TransportModel
						{
							TrnID = rdr.GetInt32(0),
							TrnName = rdr.GetString(1)
						});
					}
				}
			}
			return list;
		}


		public JsonResult GetControlAcc(string srName, string productName, string refNo)
        {
            var username = HttpContext.Session.GetString("Username");

            var contrlacc = new List<ControlAccModel>();

            if (username == "Admin")
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.TBLSTCAREAALLO.ControlAcc AS AHead, dbo.TBLSTCBUYDETLS7.ProductName, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                      dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                WHERE      (dbo.TBLSTCBUYDETLS7.ProductName = @ProductName) AND (dbo.TBLSTCAREAALLO.Ref = @RefNo)
                                                ORDER BY AHead", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@ProductName", productName);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new ControlAccModel
                        {
                            AHead = reader["AHead"].ToString(),


                        });
                    }



                }
            }
            else
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.TBLSTCAREAALLO.ControlAcc AS AHead, dbo.TBLSTCBUYDETLS7.ProductName, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                      dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                WHERE     (dbo.TBLSTC7000253622.SrName = @SrName) AND (dbo.TBLSTCBUYDETLS7.ProductName = @ProductName) AND (dbo.TBLSTCAREAALLO.Ref = @RefNo)
                                                ORDER BY AHead", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@ProductName", productName);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new ControlAccModel
                        {
                            AHead = reader["AHead"].ToString(),


                        });
                    }



                }
            }


            return Json(contrlacc);
        }




    
      


        [HttpGet]
        public JsonResult GetCustomerInfo(string controlAccount, string custID)
        {
            string customerId = "";
            string customerName = "";
            string customerMobile = "";
            string customerAddress = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query = @"SELECT     CustID, BusinessName, CustContact, CustAddress, ControlAC
                                FROM         dbo.TBLSTCBUYDETLS7
                                WHERE     (ControlAC = @ControlAccountNo) AND (CustID = @CustID)";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@ControlAccountNo", controlAccount);
                cmd.Parameters.AddWithValue("@CustID", custID);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    customerId = reader["CustID"].ToString();
                    customerName = reader["BusinessName"].ToString();
                    customerMobile = reader["CustContact"].ToString();
                    customerAddress = reader["CustAddress"].ToString();
                }
            }

            return Json(new { CustomerID = customerId, CustomerName = customerName, CustomerMobile = customerMobile, CustomerAddress = customerAddress });
        }






        [HttpGet]
        public JsonResult GetCustomers(string ControlAcc, string ProductName)
        {
            var customers = new List<CustomerInfoModel>();


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"SELECT     CustID, BusinessName, CustContact, CustAddress, ControlAC
                                                        FROM         dbo.TBLSTCBUYDETLS7
                                                        WHERE     (ControlAC = @ControlAcc) AND (ProductName = @ProductName)", conn);
                cmd.Parameters.AddWithValue("@ControlAcc", ControlAcc);
                cmd.Parameters.AddWithValue("@ProductName", ProductName);

                SqlDataReader rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    CustomerInfoModel item = new CustomerInfoModel();

                    //******** Short IF Statement is Used Here *********
                    item.CustID = !rdr.IsDBNull(rdr.GetOrdinal("CustID")) ? rdr.GetString(rdr.GetOrdinal("CustID")) : "N/A";

                    item.BusinessName = !rdr.IsDBNull(rdr.GetOrdinal("BusinessName")) ? rdr.GetString(rdr.GetOrdinal("BusinessName")) : "N/A";


                    customers.Add(item);
                }
            }

            return Json(customers);
        }






        [HttpGet]
        public JsonResult GetSchemes(string productName, string priceType)
        {
            var schemes = new List<SchemeModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                if (priceType == "MRP")
                {


                    SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT dbo.TBLSTC7000252155.Scheme, dbo.TBLSTC7000207990.ProductName
                                                    FROM         dbo.TBLSTC7000252155 INNER JOIN
                                                                          dbo.TBLSTC7000207990 ON dbo.TBLSTC7000252155.ItemCode = dbo.TBLSTC7000207990.ItemCode
                                                    WHERE     (dbo.TBLSTC7000207990.ProductName = @productName) AND (dbo.TBLSTC7000252155.MRP > 0) Order By ProductName", conn);

                    cmd.Parameters.AddWithValue("@productName", productName);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        schemes.Add(new SchemeModel
                        {
                            SchemeName = reader["Scheme"].ToString()
                        });
                    }
                }

                if (priceType == "Dealer Price")
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT dbo.TBLSTC7000252155.Scheme, dbo.TBLSTC7000207990.ProductName
                                                    FROM         dbo.TBLSTC7000252155 INNER JOIN
                                                                          dbo.TBLSTC7000207990 ON dbo.TBLSTC7000252155.ItemCode = dbo.TBLSTC7000207990.ItemCode
                                                    WHERE     (dbo.TBLSTC7000252155.DealerPrice > 0) AND (dbo.TBLSTC7000207990.ProductName = @productName) Order By ProductName", conn);

                    cmd.Parameters.AddWithValue("@productName", productName);
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        schemes.Add(new SchemeModel
                        {
                            SchemeName = reader["Scheme"].ToString()
                        });
                    }
                }







            }
            return Json(schemes);
        }



        [HttpGet]
        public JsonResult GetProduct(string Ref)
        {
            var product = new List<ProductSchemeModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();


                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT ItemCode, ItemName, ProductName, 0 AS Qty, 0 AS Rate, 0 AS Discount, 0 AS Amount
                                                FROM         dbo.TBLSTC7000207990
                                                WHERE     (ProductName = @Ref)
                                                ORDER BY ItemName", conn);

                cmd.Parameters.AddWithValue("@Ref", Ref);

                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    product.Add(new ProductSchemeModel
                    {
                        ProductName = reader["ProductName"].ToString(),
                        ItemCode = reader["ItemCode"].ToString(),
                        ItemName = reader["ItemName"].ToString(),
                        Qty = Convert.ToInt32(reader["Qty"]),
                        Rate = Convert.ToInt32(reader["Rate"]),
                        Discount = Convert.ToInt32(reader["Discount"]),
                        Amount = Convert.ToInt32(reader["Amount"])

                    });
                }



            }
            return Json(product);
        }



        [HttpPost]
        public IActionResult BulkInsertSalesOrders([FromBody] List<SalesOrderCreateModel> salesOrders)
        {


            string voucherRef = "";
            string editRef = salesOrders[0].RefEdit;
            DateTime trnDate = salesOrders[0].TDate;
            decimal myGDis = salesOrders[0].GrossDiscount;
            double myTotal = salesOrders[0].TotalAmount;

            //***** Checking Whether the Ref is null or Not then delete before edit*******

            if (!string.IsNullOrEmpty(editRef))
            {

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from TBLSTC7000253755  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                voucherRef = editRef;
            }
            else
            {

                voucherRef = create_ref_sales_order(trnDate);

            }


            var myIss = FindIssueNumber(voucherRef);

            var mySrId = get_sales_person_id();



            //***** Store Data into Table*******

            if (salesOrders == null || salesOrders.Count == 0)
            {
                return BadRequest("No data received.");
            }


            using var conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting"));
            {
                conn.Open();

                int rowIndex = 0;
                foreach (var order in salesOrders)
                {


                    using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO TBLSTC7000253755
                            (ComID, IssNo, BrID, VrSL, VrType, TDate, Ref, ItemCode,  ItemName, Qty, Rate, Discount, Amount,
                             RemarksDO, RemarksApp, StatusDO, ActiveMode, StatusDC, RefDO, RemarksDC, CustID, SrID, GrossDiscount, Destination, ContactNo,VechileNo, PayMode, PayDate, PayAmount)
                            VALUES
                            (@ComID, @IssNo, @BrID, @VrSL, @VrType, @TDate, @Ref, @ItemCode, @ItemName, @Qty, @Rate, @Discount, @Amount,
                             @RemarksDO, @RemarksApp, @StatusDO, @ActiveMode, @StatusDC, @RefDO, @RemarksDC, @CustID, @SrID, @GrossDiscount, @Destination, @ContactNo, @VechileNo, @PayMode, @PayDate, @PayAmount);
                            ", conn))
                    {
                        cmd.Parameters.AddWithValue("@ComID", 1);
                        cmd.Parameters.AddWithValue("@IssNo", myIss + 1);
                        cmd.Parameters.AddWithValue("@VrSL", rowIndex);

                        cmd.Parameters.AddWithValue("@BrID", (object?)order.BrID ?? 0);
                        cmd.Parameters.AddWithValue("@VrType", (object?)"SO");

                        cmd.Parameters.AddWithValue("@TDate", (object?)order.TDate ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Ref", (object?)voucherRef ?? DBNull.Value);

                        cmd.Parameters.AddWithValue("@ItemCode", order.ItemCode);
                        cmd.Parameters.AddWithValue("@ItemName", order.ItemName);
                        cmd.Parameters.AddWithValue("@Qty", order.Qty);
                        cmd.Parameters.AddWithValue("@Rate", order.Rate);

                        double myDis = 0;
                        if (order.Qty > 0 && order.Discount > 0)
                        {
                            myDis = order.Discount / order.Qty;  // safe division
                        }

                        cmd.Parameters.AddWithValue("@Discount", myDis);
                        cmd.Parameters.AddWithValue("@Amount", order.Amount);


                        cmd.Parameters.AddWithValue("@RemarksDO", (object?)order.RemarksDO ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@RemarksApp", (object?)order.RemarksApp ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@StatusDO", (object?)order.StatusDO ?? "Pending");
                        cmd.Parameters.AddWithValue("@ActiveMode", (object?)"Yes");
                        cmd.Parameters.AddWithValue("@StatusDC", (object?)order.StatusDC ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@RefDO", (object?)voucherRef ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@RemarksDC", (object?)order.RemarksDC ?? DBNull.Value);

                        cmd.Parameters.AddWithValue("@CustID", (object?)order.CustID ?? DBNull.Value);

                        cmd.Parameters.AddWithValue("@Destination", (object?)order.Destination ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ContactNo", (object?)order.ContactNo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@VechileNo", (object?)order.VechileNo ?? DBNull.Value);


                        cmd.Parameters.AddWithValue("@SrID", (object?)order.SrID ?? mySrId);
                        cmd.Parameters.AddWithValue("@GrossDiscount", (object?)order.GrossDiscount ?? 0);

                        cmd.Parameters.AddWithValue("@PayMode", (object?)order.PayMode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@PayDate", (object?)order.PayDate ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@PayAmount", (object?)order.PayAmount ?? 0);   

                        cmd.ExecuteNonQuery();


                        rowIndex++;
                    }
                }


                //**** Update data in Approval Table ****

                UpdateApprovalStatusToNull(voucherRef);

                SaveDataToApprovalStagesPending(voucherRef, myIss, myTotal, salesOrders[0].RemarksDC);



                return Ok(new { message = "Sales orders inserted successfully" });




            }


        }





        [HttpPost("Sales/SalesOrder")]
        public IActionResult StoreSalesOrderXXX(string editRef, int br_id, int VrSL, string VrType, DateTime trnDate,
                                                string voucherRef, string[] itemCode, string[] itemName, float[] qty, float[] rate, float[] totalDiscount, float[] amount,
                                                string RemarksDO, string RemarksApp, string StatusDO, string ActiveMode, string StatusDC,
                                                 string RemarksDC, string CustName, string SrID, float myGDis, float myTotal)

        {

            //***** Checking Whether the Ref is null or Not then delete before edit*******

            if (!string.IsNullOrEmpty(editRef))
            {

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from TBLSTC7000253755  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {



                voucherRef = create_ref_sales_order(trnDate);

            }



            var myIss = FindIssueNumber(voucherRef);

            var mySrId = get_sales_person_id();

            float myDis = 0;


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                for (int i = 0; i < itemName.Length; i++)
                {

                    if (qty[i] > 0)
                    {

                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO TBLSTC7000253755
                            (ComID, IssNo, BrID, VrSL, VrType, TDate, Ref, ItemCode,  ItemName, Qty, Rate, Discount, Amount,
                             RemarksDO, RemarksApp, StatusDO, ActiveMode, StatusDC, RefDO, RemarksDC, CustID, SrID, GrossDiscount)
                            VALUES
                            (@ComID, @IssNo, @BrID, @VrSL, @VrType, @TDate, @Ref, @ItemCode, @ItemName, @Qty, @Rate, @Discount, @Amount,
                             @RemarksDO, @RemarksApp, @StatusDO, @ActiveMode, @StatusDC, @RefDO, @RemarksDC, @CustID, @SrID, @GrossDiscount);
                            ", conn))
                        {
                            cmd.Parameters.AddWithValue("@ComID", 1);
                            cmd.Parameters.AddWithValue("@IssNo", myIss + 1);
                            cmd.Parameters.AddWithValue("@VrSL", i);
                            cmd.Parameters.AddWithValue("@BrID", (object?)br_id ?? 0);
                            cmd.Parameters.AddWithValue("@VrType", (object?)VrType ?? "SO");
                            cmd.Parameters.AddWithValue("@TDate", (object?)trnDate ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Ref", (object?)voucherRef ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@ItemCode", (object?)itemCode[i] ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@ItemName", (object?)itemName[i] ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Qty", qty[i]);
                            cmd.Parameters.AddWithValue("@Rate", rate[i]);


                            if (totalDiscount[i] > 0)
                            {
                                myDis = totalDiscount[i] / qty[i];

                            }
                            else
                            {
                                myDis = 0;
                            }

                            cmd.Parameters.AddWithValue("@Discount", myDis);
                            cmd.Parameters.AddWithValue("@Amount", amount[i]);

                            cmd.Parameters.AddWithValue("@RemarksDO", (object?)RemarksDO ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@RemarksApp", (object?)RemarksApp ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@StatusDO", (object?)StatusDO ?? "Pending");
                            cmd.Parameters.AddWithValue("@ActiveMode", (object?)ActiveMode ?? "Yes");
                            cmd.Parameters.AddWithValue("@StatusDC", (object?)StatusDC ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@RefDO", (object?)voucherRef ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@RemarksDC", (object?)RemarksDC ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@CustID", (object?)CustName ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@SrID", (object?)SrID ?? mySrId);
                            cmd.Parameters.AddWithValue("@GrossDiscount", myGDis);

                            cmd.ExecuteNonQuery();




                        }

                    }



                }

                conn.Close();

                ViewData["Msg"] = string.Format("Entry upadated successfully!");

            }


            //**** Update data in Approval Table ****

            UpdateApprovalStatusToNull(voucherRef);

            SaveDataToApprovalStagesPending(voucherRef, myIss, myTotal, RemarksDC);



            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            //***** Reload Voucher Ref/Number *******

            DateTime myDate = DateTime.Now;

            string myVch_SO = create_ref_sales_order(myDate);

            //***** End of Reload *******



            var model = new SalesOrderModel
            {
                Branches = GetBranches(),
                Product = GetProducts(),
                //ControlAcc = GetControlAcc()
                areaZoneRef = GetAreaZoneRef(),
                myReferance_SO = myVch_SO
            };


            return View("SalesOrder", model);
        }




        public int FindIssueNumber(string reference)
        {
            int myIssueNo = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT MAX(IssNo) AS IssNo FROM TBLSTC7000253755 WHERE Ref = @Ref";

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

        public void UpdateApprovalStatusToNull(string reference)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "UPDATE TBLSTCORDSTAGE SET Status = @Status WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Set Status = NULL
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = DBNull.Value;

                    // Use parameterized query for safety
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    cmd.ExecuteNonQuery();
                }
            }
        }


        public void SaveDataToApprovalStagesPending(string reference, int myIssueNo, double totalAmount, string remarks)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"INSERT INTO TBLSTCORDSTAGE
                            (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                            VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = reference;
                    cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = "Sales Person";
                    cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;
                    cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = myIssueNo + 1;
                    cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = "NSM";
                    cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = totalAmount;
                    cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Pending";
                    cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = remarks ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                    cmd.ExecuteNonQuery();
                }
            }
        }



        public List<SalesOrderVoucherModel> GetSalesOrderVoucherList(DateTime opDate, DateTime clDate)
        {


            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            ViewBag.User = username;

            //**** End of Seession Username ****

            var userLevel = FindUserLevel(username);


            var vouchers = new List<SalesOrderVoucherModel>();

            string query;

            if (userLevel == "Level-01")
            {

                query = @"SELECT     Ref, TDate, Amount, Status, Answar, Notes, BusinessName, ControlAC, UserName
                        FROM         dbo.Query_SalesOrder_Stages_3
                        WHERE     (UserName = @User)";
            }
            else {

                query = @"SELECT  Ref, TDate, Amount, Status, Answar, Notes, BusinessName, ControlAC
                            FROM    dbo.Query_SalesOrder_Stages
                            WHERE   Status = N'Active'
                            AND     (Originator = N'Sales Person' OR IssTo = N'Sales Person')
                            ORDER BY Ref, TDate";

            }


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = username;

                con.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        vouchers.Add(new SalesOrderVoucherModel
                        {
                            Ref = rdr["Ref"].ToString(),
                            TDate = Convert.ToDateTime(rdr["TDate"]),
                            Customer = $"{rdr["ControlAC"]} : {rdr["BusinessName"]}",
                            Amount = Convert.ToInt64(rdr["Amount"]),
                            Status = rdr["Status"].ToString(),
                            Answar = rdr["Answar"].ToString(),
                            Notes = rdr["Notes"].ToString()
                        });
                    }
                }
            }

            return vouchers;
        }



        public List<SalesOrderVoucherModel> GetSalesOrderVoucherListXXX(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();


            //****** This Code is for Originator

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (Originator = N'Sales Person') Order by Ref, TDate", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " : " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Status = rdr["Status"].ToString();
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            //****** This Code is for Issue To
            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (IssTo = N'Sales Person') Order by Ref ", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Status = rdr["Status"].ToString();
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            return ListOfVoucher;

        }



        [HttpGet]
        public IActionResult GetRate(string itemCode, string scheme, string price)
        {
            decimal rate = 0;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                if(price == "MRP")
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT MRP As Rate FROM TBLSTC7000252155 WHERE ItemCode = @ProductId AND Scheme=@Scheme", con))
                    {
                        cmd.Parameters.AddWithValue("@ProductId", itemCode);
                        cmd.Parameters.AddWithValue("@Scheme", scheme);

                        con.Open();
                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            rate = Convert.ToDecimal(result);
                        }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT DealerPrice As Rate FROM TBLSTC7000252155 WHERE ItemCode = @ProductId AND Scheme=@Scheme", con))
                    {
                        cmd.Parameters.AddWithValue("@ProductId", itemCode);
                        cmd.Parameters.AddWithValue("@Scheme", scheme);

                        con.Open();
                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            rate = Convert.ToDecimal(result);
                        }
                    }
                }

              
            }

            return Json(new { rate });
        }




        [HttpGet]
        public JsonResult GetProductScheme(string Ref)
        {
            var product = new List<ProductSchemeModel>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();


                SqlCommand cmd = new SqlCommand(@"SELECT    ItemCode,  ItemName, 0 AS Qty, DealerPrice AS Rate, Discount, 0 AS Amount
                                             FROM         dbo.TBLSTC7000252155
                                             WHERE     (Scheme = @Ref) Order By ItemName", conn);

                cmd.Parameters.AddWithValue("@Ref", Ref);

                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    product.Add(new ProductSchemeModel
                    {
                        ItemCode = reader["ItemCode"].ToString(),
                        ItemName = reader["ItemName"].ToString(),
                        Qty = Convert.ToInt32(reader["Qty"]),
                        Rate = Convert.ToInt32(reader["Rate"]),
                        Discount = Convert.ToInt32(reader["Discount"]),
                        Amount = Convert.ToInt32(reader["Amount"])

                    });
                }



            }
            return Json(product);
        }

        [HttpGet]
        public JsonResult GetOrderItems(string Product)
        {
            var product = new List<InvtMaster>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();


                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT ItemCode, ItemName
                                                FROM         dbo.TBLSTC7000207990
                                                WHERE     (ProductName = @Product)
                                                ORDER BY ItemName", conn);

                cmd.Parameters.AddWithValue("@Product", Product);

                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    product.Add(new InvtMaster
                    {
                        ItemCode = reader["ItemCode"].ToString(),
                        ItemName = reader["ItemName"].ToString(),


                    });
                }



            }
            return Json(product);
        }


        [HttpGet]
        public IActionResult GetControlAccBalance(string debitAC)
        {
            double drBal = 0;
            double crBal = 0;
            string balanceText = string.Empty;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string sqlStatement = @"
                    SELECT     SUM(Amount) AS Amount
                    FROM         dbo.TBLACC110050510
                    WHERE     (AHead = @AHead) AND (Ref <> N'.Opening')";

                using (SqlCommand cmd = new SqlCommand(sqlStatement, conn))
                {
                    cmd.Parameters.AddWithValue("@AHead", debitAC);


                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        double amount = Convert.ToDouble(result);

                        if (amount >= 0)
                        {
                            drBal = amount;
                            balanceText = drBal.ToString("#,###.00") + " Dr";
                        }
                        else
                        {
                            crBal = -amount;
                            balanceText = crBal.ToString("#,###.00") + " Cr";
                        }
                    }
                    else
                    {
                        balanceText = ".00 Dr";
                    }
                }
            }

            // Return as JSON (can also return to View if needed)
            return Json(new { Balance = balanceText });
        }


        [HttpGet]
        public IActionResult GetCustomerBalance(string debitAC, string subID)
        {
            double drBal = 0;
            double crBal = 0;
            string balanceText = string.Empty;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string sqlStatement = @"
                            SELECT     SUM(Amount) AS Amount
                            FROM         dbo.TBLACC110050510
                            WHERE     (AHead = @DebitAC) AND (SubID = @SubID)";

                using (SqlCommand cmd = new SqlCommand(sqlStatement, conn))
                {
                    cmd.Parameters.AddWithValue("@DebitAC", debitAC);
                    cmd.Parameters.AddWithValue("@SubID", subID);



                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        double amount = Convert.ToDouble(result);

                        if (amount >= 0)
                        {
                            drBal = amount;
                            balanceText = drBal.ToString("#,###.00") + " Dr";
                        }
                        else
                        {
                            crBal = -amount;
                            balanceText = crBal.ToString("#,###.00") + " Cr";
                        }
                    }
                    else
                    {
                        balanceText = ".00 Dr";
                    }
                }
            }

            // Return as JSON (can also return to View if needed)
            return Json(new { Balance = balanceText });
        }


        [HttpGet]
        public IActionResult GetCustomerAge(string controlAcc)
        {
            string myControlAcc = "";
            double myAge1 = 0;
            double myAge2 = 0;
            double myAge3 = 0;
            double myAge4 = 0;
            double myAge5 = 0;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SP_SALES_IND_AGE", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@ControlAcc", SqlDbType.VarChar, 100).Value = controlAcc;
                    cmd.Parameters.Add("@OpeningDate", SqlDbType.DateTime).Value = new DateTime(2025, 1, 1);
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = DateTime.Now;
                    cmd.Parameters.Add("@AgeSlab1", SqlDbType.Int).Value = 30;
                    cmd.Parameters.Add("@AgeSlab2", SqlDbType.Int).Value = 90;
                    cmd.Parameters.Add("@AgeSlab3", SqlDbType.Int).Value = 180;
                    cmd.Parameters.Add("@AgeSlab4", SqlDbType.Int).Value = 360;

                    con.Open();

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            DataRow row = dt.Rows[0];

                            myControlAcc = row["ControlAC"]?.ToString();

                            myAge1 = row["AgeSlab1"] != DBNull.Value ? Convert.ToDouble(row["AgeSlab1"]) : 0;
                            myAge2 = row["AgeSlab2"] != DBNull.Value ? Convert.ToDouble(row["AgeSlab2"]) : 0;
                            myAge3 = row["AgeSlab3"] != DBNull.Value ? Convert.ToDouble(row["AgeSlab3"]) : 0;
                            myAge4 = row["AgeSlab4"] != DBNull.Value ? Convert.ToDouble(row["AgeSlab4"]) : 0;
                            myAge5 = row["AgeSlab5"] != DBNull.Value ? Convert.ToDouble(row["AgeSlab5"]) : 0;
                        }
                    }
                }
            }

            return Json(new
            {
                ControlAC = myControlAcc,
                AgeSlab1 = myAge1,
                AgeSlab2 = myAge2,
                AgeSlab3 = myAge3,
                AgeSlab4 = myAge4,
                AgeSlab5 = myAge5
            });
        }

        [HttpGet]
        public IActionResult GetInventoryBalance(string productType, string itemCode, string username)
        {
            //var username = HttpContext.Session.GetString("Username");

            double myBalance = 0;
            string myUnit = "";
            string myBalanceText = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SP_INV_REP_IND_Qty", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    // Correct parameter order
                    cmd.Parameters.Add("@ProductType", SqlDbType.VarChar, 50).Value = productType;
                    cmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode;
                    cmd.Parameters.Add("@UserName", SqlDbType.VarChar, 50).Value = username;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = DateTime.Now;

                    con.Open();

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        if (dt.Rows.Count > 0 && dt.Rows[0]["Qty"] != DBNull.Value)
                        {
                            myBalance = Convert.ToDouble(dt.Rows[0]["Qty"]);
                            myUnit = dt.Rows[0]["Unit"].ToString();
                        }

                        myBalanceText = myBalance.ToString("#,###.00") + " " + myUnit;
                    }
                }
            }



            return Json(new { Balance = myBalance, Unit = myUnit, BalanceText = myBalanceText });
        }


        [HttpGet]
        public IActionResult GetInventoryBalanceXX(string itemName)
        {
            double myBalance = 0;
            string myBalanceText = string.Empty;

            // Connection string from appsettings.json
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))

            {
                conn.Open();

                string sqlStatement = @" SELECT     dbo.Query_Inv_Total_Stock.ItemName, dbo.TBLSTC7000207990.Unit, SUM(dbo.Query_Inv_Total_Stock.Qty) AS Qty
                                        FROM         dbo.Query_Inv_Total_Stock INNER JOIN
                                                              dbo.TBLSTC7000207990 ON dbo.Query_Inv_Total_Stock.ItemName = dbo.TBLSTC7000207990.ItemName
                                        GROUP BY dbo.Query_Inv_Total_Stock.ItemName, dbo.TBLSTC7000207990.Unit
                                        HAVING      (dbo.Query_Inv_Total_Stock.ItemName = @ItemName)";

                using (SqlCommand sqlCmd = new SqlCommand(sqlStatement, conn))
                {
                    sqlCmd.Parameters.AddWithValue("@ItemName", itemName);

                    using (SqlDataAdapter sqlDa = new SqlDataAdapter(sqlCmd))
                    {
                        DataTable dt = new DataTable();
                        sqlDa.Fill(dt);

                        if (dt.Rows.Count > 0 && dt.Rows[0]["Qty"] != DBNull.Value)
                        {
                            myBalance = Convert.ToDouble(dt.Rows[0]["Qty"]);
                            myUnit = dt.Rows[0]["Unit"].ToString();
                        }

                        myBalanceText = myBalance.ToString("#,###.00") + " " + myUnit;
                    }
                }
            }

            // You can return as JSON or pass to Razor View
            return Json(new { Balance = myBalance, Unit = myUnit, BalanceText = myBalanceText });
        }



        [HttpGet]
        public IActionResult GetPendingOrderQty(string itemCode, string userName)
        {
            double myBalance = 0;
           
            string myBalanceText = string.Empty;

            // Connection string from appsettings.json
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))

            {
                conn.Open();

                if (userName == "Admin")
                {
                    //string sqlStatement = @"SELECT     SUM(dbo.TBLSTC7000253755.Qty) AS Qty
                    //                FROM         dbo.TBLSTC7000253755 INNER JOIN
                    //                                      dbo.TBLSTCORDSTAGE ON dbo.TBLSTC7000253755.Ref = dbo.TBLSTCORDSTAGE.Ref
                    //                WHERE     (dbo.TBLSTC7000253755.ItemCode = @ItemCode) AND (dbo.TBLSTCORDSTAGE.Status = N'Active') AND (dbo.TBLSTCORDSTAGE.Originator = N'Accounts')";

                    string sqlStatement = @"SELECT     SUM(dbo.TBLSTC7000253755.Qty) AS Qty
                                        FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                dbo.TBLSTCORDSTAGE ON dbo.TBLSTC7000253755.Ref = dbo.TBLSTCORDSTAGE.Ref
                                        WHERE     (dbo.TBLSTC7000253755.ItemCode = @ItemCode) AND (dbo.TBLSTCORDSTAGE.Status = N'Active') AND (dbo.TBLSTCORDSTAGE.Answar = N'Pending')";



                    using (SqlCommand sqlCmd = new SqlCommand(sqlStatement, conn))
                    {
                        sqlCmd.Parameters.AddWithValue("@ItemCode", itemCode);

                        using (SqlDataAdapter sqlDa = new SqlDataAdapter(sqlCmd))
                        {
                            DataTable dt = new DataTable();
                            sqlDa.Fill(dt);

                            if (dt.Rows.Count > 0 && dt.Rows[0]["Qty"] != DBNull.Value)
                            {
                                myBalance = Convert.ToDouble(dt.Rows[0]["Qty"]);

                            }

                            myBalanceText = myBalance.ToString("#,###.00");
                        }
                    }
                }
                else
                {
                    //string sqlStatement = @"SELECT     SUM(dbo.TBLSTC7000253755.Qty) AS Qty
                    //                        FROM         dbo.TBLSTC7000253755 INNER JOIN
                    //                                              dbo.TBLSTCORDSTAGE ON dbo.TBLSTC7000253755.Ref = dbo.TBLSTCORDSTAGE.Ref
                    //                        WHERE     (dbo.TBLSTC7000253755.ItemCode = @ItemCode) AND (dbo.TBLSTCORDSTAGE.Status = N'Active') AND (dbo.TBLSTCORDSTAGE.Originator = N'Accounts') AND 
                    //                                              (dbo.TBLSTC7000253755.BrID IN
                    //                                                  (SELECT     Id
                    //                                                    FROM          dbo.TBLCOM110070105
                    //                                                    WHERE      (UserName = @UserName) AND (ModuleName = N'Branch')))";

                    string sqlStatement = @"SELECT     SUM(dbo.TBLSTC7000253755.Qty) AS Qty
                                            FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                  dbo.TBLSTCORDSTAGE ON dbo.TBLSTC7000253755.Ref = dbo.TBLSTCORDSTAGE.Ref
                                            WHERE     (dbo.TBLSTC7000253755.ItemCode = @ItemCode) AND (dbo.TBLSTCORDSTAGE.Status = N'Active') AND (dbo.TBLSTCORDSTAGE.Answar = N'Pending') AND 
                                                                  (dbo.TBLSTC7000253755.BrID IN
                                                                      (SELECT     Id
                                                                        FROM          dbo.TBLCOM110070105
                                                                        WHERE      (UserName = @UserName) AND (ModuleName = N'Branch')))";


                    using (SqlCommand sqlCmd = new SqlCommand(sqlStatement, conn))
                    {
                        sqlCmd.Parameters.AddWithValue("@ItemCode", itemCode);
                        sqlCmd.Parameters.AddWithValue("@UserName", userName);

                        using (SqlDataAdapter sqlDa = new SqlDataAdapter(sqlCmd))
                        {
                            DataTable dt = new DataTable();
                            sqlDa.Fill(dt);

                            if (dt.Rows.Count > 0 && dt.Rows[0]["Qty"] != DBNull.Value)
                            {
                                myBalance = Convert.ToDouble(dt.Rows[0]["Qty"]);

                            }

                            myBalanceText = myBalance.ToString("#,###.00");
                        }
                    }

                }

               
            }

            // You can return as JSON or pass to Razor View
            return Json(new { Balance = myBalance, Unit = myUnit, BalanceText = myBalanceText });
        }



        //***************************************************//
        //******* 2- Sales Order List  ********//
        //***************************************************//



        [HttpGet("Sales/SalesOrderList")]
        public IActionResult SalesOrderList(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;



            var ULevel = FindUserLevel(username);

            ViewBag.userLevel = ULevel;



            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetSalesOrderVoucherList(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("SalesOrderList", SOVchlList);

        }






        public IActionResult DeleteSalesOrderVoucher(string Ref, DateTime myOpDate, DateTime myClDate)
        {



            if (!string.IsNullOrEmpty(Ref))
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "delete from TBLSTC7000253755  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", Ref);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "delete from TBLSTCORDSTAGE  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", Ref);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                ViewData["Msg"] = string.Format("Voucher deleted successfully!");
            }



            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetSalesOrderVoucherList(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };


            return View("SalesOrderList", SOVchlList);

        }


        [HttpGet("Sales/RepSalesVoucher")]
        public IActionResult RepSalesVoucher(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetSalesVoucherDetails(Ref);



            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myVoucherDetails = myVch,



            };


            return View("RepSalesVoucher", VchDetails);
        }



        public List<SalesDetailForReport> GetSalesVoucherDetails(string Ref)
        {
            

            List<SalesDetailForReport> ListOfData = new List<SalesDetailForReport>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.TBLSTC7000253755.VrType, dbo.TBLSTC7000253755.Ref,dbo.TBLSTC7000253755.TDate, dbo.TBLACC110050250.BrName, dbo.TBLSTCBUYDETLS7.ControlAC, dbo.TBLSTC7000253755.CustID, 
                                              dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTC7000253755.ItemCode, dbo.TBLSTC7000253755.ItemName, dbo.TBLSTC7000207990.Unit, dbo.TBLSTC7000253755.Qty, 
                                                                      dbo.TBLSTC7000253755.Rate, dbo.TBLSTC7000253755.Discount, dbo.TBLSTC7000253755.Amount, dbo.TBLSTC7000253755.GrossDiscount,dbo.TBLSTC7000253755.RemarksDC
                                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                      dbo.TBLACC110050250 ON dbo.TBLSTC7000253755.BrID = dbo.TBLACC110050250.BrID INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTC7000253755.CustID = dbo.TBLSTCBUYDETLS7.CustID INNER JOIN
                                                                      dbo.TBLSTC7000207990 ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode
                                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesDetailForReport MyData = new SalesDetailForReport();

                    MyData.VrType = rdr["VrType"].ToString();
                    MyData.Ref = rdr["Ref"].ToString();
                    MyData.TDate = Convert.ToDateTime(rdr["TDate"]);
                    MyData.BrName = rdr["BrName"].ToString();
                    MyData.ControlAC = rdr["ControlAC"].ToString();
                    MyData.CustID = rdr["CustID"].ToString();
                    MyData.CustName = rdr["BusinessName"].ToString();
                    MyData.ItemCode = rdr["ItemCode"].ToString();
                    MyData.ItemName = rdr["ItemName"].ToString();
                    MyData.Unit = rdr["Unit"].ToString();
                    MyData.Rate = Convert.ToInt64(rdr["Rate"]);
                    MyData.Qty = Convert.ToInt64(rdr["Qty"]);
                    MyData.Discount = Convert.ToInt64(rdr["Discount"]);
                    MyData.Amount = Convert.ToInt64(rdr["Amount"]);
                    MyData.GrossDiscount = Convert.ToInt64(rdr["GrossDiscount"]);
                    MyData.RemarksDC = rdr["RemarksDC"].ToString();

                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }

        [HttpGet("Sales/RepSalesInvoice")]
        public IActionResult RepSalesInvoice(string Ref)
        {
            
            var myCom = GetComapnyInfo();
           

            var myVch = GetSalesInvoice(Ref);

            


            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myVoucherDetails = myVch,



            };




            return View("RepSalesInvoice", VchDetails);
        }




        public List<SalesDetailForReport> GetSalesInvoice(string refNo)
        {
            var jsonResult = FindInventoryType(refNo) as JsonResult;
            string invType = (jsonResult?.Value as dynamic)?.invType;

            var list = new List<SalesDetailForReport>();
            string connectionString = _configuration.GetConnectionString("MyConnectionSting");

            string query;

            if (invType == "Common")
            {
                query = @"SELECT     dbo.TBLSTC7000252144.ComID, dbo.TBLSTC7000252144.BrID, dbo.TBLACC110050250.BrName, dbo.TBLSTC7000252144.VrType, dbo.TBLSTC7000252144.VrSL, dbo.TBLSTC7000252144.TDate, 
                      dbo.TBLSTC7000252144.Ref, dbo.TBLSTC7000252144.ItemCode, dbo.TBLSTC7000252144.ItemName, dbo.TBLSTC7000252144.Qty, dbo.TBLSTC7000252144.Rate, 
                      dbo.TBLSTC7000252144.Discount, dbo.TBLSTC7000252144.Amount, dbo.TBLSTC7000252144.SDPer, dbo.TBLSTC7000252144.SD, dbo.TBLSTC7000252144.VATPer, dbo.TBLSTC7000252144.VAT, 
                      dbo.TBLSTC7000252144.GrossDiscount, dbo.TBLSTC7000252144.AIT, dbo.TBLSTC7000252144.CustID, dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCBUYDETLS7.PropietorName, 
                      dbo.TBLSTCBUYDETLS7.CustBIN, dbo.TBLSTCBUYDETLS7.CustAddress, dbo.TBLSTCBUYDETLS7.CustContact, dbo.TBLSTCBUYDETLS7.VATReg, dbo.TBLSTC7000207990.Unit, 
                      dbo.TBLSTC7000252144.UserName, dbo.TBLSTC7000252144.Destination, dbo.TBLSTC7000252144.VechileNo, dbo.TBLSTC7000252144.CustContact AS ContactNo, 
                      dbo.TBLSTC7000252144.Currency, dbo.TBLSTC7000252144.Unit2, dbo.TBLSTC7000252144.Narration2, dbo.TBLSTC7000207990.ChGroup, dbo.TBLSTCBUYDETLS7.ControlAC, 
                                              dbo.TBLSTC7000252144.SORef
                        FROM         dbo.TBLSTC7000252144 INNER JOIN
                                              dbo.TBLACC110050250 ON dbo.TBLSTC7000252144.BrID = dbo.TBLACC110050250.BrID INNER JOIN
                                              dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTC7000252144.CustID = dbo.TBLSTCBUYDETLS7.CustID INNER JOIN
                                              dbo.TBLSTC7000207990 ON dbo.TBLSTC7000252144.ItemCode = dbo.TBLSTC7000207990.ItemCode
                        WHERE     (dbo.TBLSTC7000252144.SORef = @Ref)";
            }
            else
            {
                query = @"SELECT     dbo.TBLSTC700UNDTLS.ComID, dbo.TBLSTC700UNDTLS.BrID, dbo.TBLACC110050250.BrName, dbo.TBLSTC700UNDTLS.VrType, MAX(dbo.TBLSTC700UNDTLS.VrSL) AS Expr1, 
                      dbo.TBLSTC700UNDTLS.TDate, dbo.TBLSTC700UNDTLS.Ref, dbo.TBLSTC700UNDTLS.ItemCode, dbo.TBLSTC700UNDTLS.ItemName, SUM(dbo.TBLSTC700UNDTLS.Qty) AS Qty, 
                      AVG(dbo.TBLSTC700UNDTLS.Rate) AS Rate, AVG(dbo.TBLSTC700UNDTLS.Discount) AS Discount, SUM(dbo.TBLSTC700UNDTLS.Amount) AS Amount, SUM(dbo.TBLSTC700UNDTLS.SDPer) 
                      AS SDPer, SUM(dbo.TBLSTC700UNDTLS.SD) AS SD, MAX(dbo.TBLSTC700UNDTLS.VATPer) AS VATPer, SUM(dbo.TBLSTC700UNDTLS.VAT) AS VAT, SUM(dbo.TBLSTC700UNDTLS.GrossDiscount) 
                      AS GrossDiscount, SUM(dbo.TBLSTC700UNDTLS.AIT) AS AIT, dbo.TBLSTC700UNDTLS.CustID, dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCBUYDETLS7.PropietorName, 
                      dbo.TBLSTCBUYDETLS7.CustBIN, dbo.TBLSTCBUYDETLS7.CustAddress, dbo.TBLSTCBUYDETLS7.CustContact, dbo.TBLSTCBUYDETLS7.VATReg, dbo.TBLSTC7000207990.Unit, 
                      dbo.TBLSTC700UNDTLS.UserName, dbo.TBLSTC700UNDTLS.Destination, dbo.TBLSTC700UNDTLS.VechileNo, dbo.TBLSTC700UNDTLS.CustContact AS ContactNo, 
                      dbo.TBLSTC700UNDTLS.Currency, dbo.TBLSTC700UNDTLS.Unit2, dbo.TBLSTC700UNDTLS.Narration2, dbo.TBLSTC7000207990.ChGroup, dbo.TBLSTCBUYDETLS7.ControlAC, 
                      dbo.TBLSTC700UNDTLS.SORef
                        FROM         dbo.TBLSTC700UNDTLS INNER JOIN
                                                dbo.TBLACC110050250 ON dbo.TBLSTC700UNDTLS.BrID = dbo.TBLACC110050250.BrID INNER JOIN
                                                dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTC700UNDTLS.CustID = dbo.TBLSTCBUYDETLS7.CustID INNER JOIN
                                                dbo.TBLSTC7000207990 ON dbo.TBLSTC700UNDTLS.ItemCode = dbo.TBLSTC7000207990.ItemCode
                        GROUP BY dbo.TBLSTC700UNDTLS.ComID, dbo.TBLSTC700UNDTLS.BrID, dbo.TBLACC110050250.BrName, dbo.TBLSTC700UNDTLS.VrType, dbo.TBLSTC700UNDTLS.TDate, dbo.TBLSTC700UNDTLS.Ref, 
                                                dbo.TBLSTC700UNDTLS.ItemCode, dbo.TBLSTC700UNDTLS.ItemName, dbo.TBLSTC700UNDTLS.CustID, dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCBUYDETLS7.PropietorName, 
                                                dbo.TBLSTCBUYDETLS7.CustBIN, dbo.TBLSTCBUYDETLS7.CustAddress, dbo.TBLSTCBUYDETLS7.CustContact, dbo.TBLSTCBUYDETLS7.VATReg, dbo.TBLSTC7000207990.Unit, 
                                                dbo.TBLSTC700UNDTLS.UserName, dbo.TBLSTC700UNDTLS.Destination, dbo.TBLSTC700UNDTLS.VechileNo, dbo.TBLSTC700UNDTLS.CustContact, dbo.TBLSTC700UNDTLS.Currency, 
                                                dbo.TBLSTC700UNDTLS.Unit2, dbo.TBLSTC700UNDTLS.Narration2, dbo.TBLSTC7000207990.ChGroup, dbo.TBLSTCBUYDETLS7.ControlAC, dbo.TBLSTC700UNDTLS.SORef
                        HAVING      (dbo.TBLSTC700UNDTLS.SORef = @Ref)";
            }
                

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.Add("@Ref", SqlDbType.VarChar).Value = refNo;

                con.Open();

                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new SalesDetailForReport
                        {
                            VrType = rdr["VrType"]?.ToString(),
                            Ref = rdr["Ref"]?.ToString(),
                            TDate = rdr.IsDBNull(rdr.GetOrdinal("TDate")) ? (DateTime?)null : rdr.GetDateTime(rdr.GetOrdinal("TDate")),
                            BrName = rdr["BrName"]?.ToString(),

                            ControlAC = rdr["ControlAC"]?.ToString(),
                            CustID = rdr["CustID"]?.ToString(),
                            CustName = rdr["BusinessName"]?.ToString(),
                            CustAddress = rdr["CustAddress"]?.ToString(),
                            CustBIN = rdr["CustBIN"]?.ToString(),
                            Destination = rdr["Destination"]?.ToString(),
                            VechileNo = rdr["VechileNo"]?.ToString(),
                            CustContact = rdr["CustContact"]?.ToString(),

                            ItemCode = rdr["ItemCode"]?.ToString(),
                            ItemName = rdr["ItemName"]?.ToString(),
                            Unit = rdr["Unit"]?.ToString(),

                            Rate = rdr["Rate"] == DBNull.Value ? 0 : Convert.ToInt64(rdr["Rate"]),
                            Qty = rdr["Qty"] == DBNull.Value ? 0 : Convert.ToInt64(rdr["Qty"]),
                            Discount = rdr["Discount"] == DBNull.Value ? 0 : Convert.ToInt64(rdr["Discount"]),
                            Amount = rdr["Amount"] == DBNull.Value ? 0 : Convert.ToInt64(rdr["Amount"]),
                            GrossDiscount = rdr["GrossDiscount"] == DBNull.Value ? 0 : Convert.ToInt64(rdr["GrossDiscount"]),

                            SORef = rdr["SORef"]?.ToString()
                        });
                    }
                }
            }

            return list;
        }





      


        // ✅ Helper method to get Inventory Type
        private string? GetInventoryTypeFromDb(string reference)
        {
            string? productType = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT dbo.TBLSTCPRODUCTS.InvType
                         FROM dbo.TBLSTC7000253755
                         INNER JOIN dbo.TBLSTC7000207990 ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode
                         INNER JOIN dbo.TBLSTCPRODUCTS ON dbo.TBLSTC7000207990.ProductName = dbo.TBLSTCPRODUCTS.ProductName
                         WHERE dbo.TBLSTC7000253755.Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.VarChar).Value = reference.Trim();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read() && !rdr.IsDBNull(0))
                        {
                            productType = rdr["InvType"].ToString();
                        }
                    }
                }
            }

            return productType;
        }










        [HttpGet]
        public JsonResult FindInventoryType(string reference)
        {
            string? productType = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     dbo.TBLSTCPRODUCTS.InvType
                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                      dbo.TBLSTC7000207990 ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode INNER JOIN
                                                      dbo.TBLSTCPRODUCTS ON dbo.TBLSTC7000207990.ProductName = dbo.TBLSTCPRODUCTS.ProductName
                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)";


                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.VarChar).Value = reference.Trim();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read() && !rdr.IsDBNull(0))
                        {
                            productType = rdr["InvType"].ToString();
                        }
                    }
                }
            }

            return Json(new
            {
                invType = productType
            });
        }




        public string? FindInventoryTypeXX(string reference)
        {
            string? productType = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     dbo.TBLSTCPRODUCTS.InvType
                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                      dbo.TBLSTC7000207990 ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode INNER JOIN
                                                      dbo.TBLSTCPRODUCTS ON dbo.TBLSTC7000207990.ProductName = dbo.TBLSTCPRODUCTS.ProductName
                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)";


                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.VarChar).Value = reference.Trim(); 

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read()) // Only one value expected
                        {
                            if (!rdr.IsDBNull(0))
                            {
                                productType = rdr["InvType"]?.ToString();
                            }
                        }
                    }
                }
            }

            return productType;
        }
        

     



        public List<Company> GetComapnyInfo()
        {
            List<Company> ListOfComapny = new List<Company>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT  ComName, Address1,Address2, OpDate, ClDate FROM dbo.TBLCOM110070000", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    Company myCompany = new Company();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myCompany.ComName = rdr["ComName"].ToString();
                    myCompany.Address1 = rdr["Address1"].ToString();
                    myCompany.Address2 = rdr["Address2"].ToString();
                    myCompany.OpDate = Convert.ToDateTime(rdr["OpDate"]);
                    myCompany.ClDate = Convert.ToDateTime(rdr["ClDate"]);


                    ListOfComapny.Add(myCompany);
                }
                con.Close();

            }

            return ListOfComapny;

        }

        //***************************************************//
        //******* 3- OrderStatus  ********//
        //***************************************************//


        [HttpGet("Sales/OrderStatus")]
        public IActionResult OrderStatus(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Session Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetSalesOrderForStatus(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("OrderStatus", SOVchlList);

        }



        public List<SalesOrderVoucherModel> GetSalesOrderForStatusXXX(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                FROM         dbo.Query_SalesOrder_Stages
                                                WHERE   (Originator = N'Sales Person') AND (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }



            return ListOfVoucher;

        }



        public List<SalesOrderVoucherModel> GetSalesOrderForStatus(DateTime OpDate, DateTime ClDate)
        {


            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            ViewBag.User = username;

            //**** End of Seession Username ****

            var userLevel = FindUserLevel(username);


            var vouchers = new List<SalesOrderVoucherModel>();

            string query;

            if (userLevel == "Level-01")
            {

                query = @"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, BusinessName, ControlAC, Notes
                        FROM         dbo.Query_SalesOrder_Stages_4
                        WHERE   (UserName = @User) AND (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))";

            }
            else
            {

                query = @"SELECT     TOP (100) PERCENT Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, BusinessName, ControlAC, Notes
                        FROM         dbo.Query_SalesOrder_Stages AS s
                        WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (IssNo =
                                                  (SELECT     MIN(IssNo) AS Expr1
                                                    FROM          dbo.Query_SalesOrder_Stages
                                                    WHERE      (Ref = s.Ref) AND (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))))
                        ORDER BY Ref, TDate";

            }


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = username;

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);

                con.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        vouchers.Add(new SalesOrderVoucherModel
                        {
                            Ref = rdr["Ref"].ToString(),
                            TDate = Convert.ToDateTime(rdr["TDate"]),
                            Customer = $"{rdr["ControlAC"]} : {rdr["BusinessName"]}",
                            Amount = Convert.ToInt64(rdr["Amount"]),
                            //Status = rdr["Status"].ToString(),
                            Answar = rdr["Answar"].ToString(),
                            Notes = rdr["Notes"].ToString()
                        });
                    }
                }
            }

            return vouchers;
        }





        [HttpGet("Sales/RepOrderStatus")]
        public IActionResult RepOrderStatus(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetSalesOrderStagesDetails(Ref);
            var mySORef = GetCustomerProduct(Ref);
            var mySPerson = GetSOSalesPerson(Ref);
            var myPayment = GetSOPaymentDetails(Ref);


            RepOrderStatusPageModel VchDetails = new RepOrderStatusPageModel()
            {
                myCompany = myCom,
                mySalesOrderStages = myVch,
                myCustomerProduct = mySORef,
                mySalesPerson = mySPerson,
                myPayDetails = myPayment

            };


            return View("RepOrderStatus", VchDetails);
        }


        [HttpGet("Sales/RepOrderStatusConfirmation")]
        public IActionResult RepOrderStatusConfirmation(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetSalesOrderStagesDetails(Ref);
            var mySORef = GetCustomerProduct(Ref);
            var mySPerson = GetSOSalesPerson(Ref);
            var myPayment = GetSOPaymentDetails(Ref);


            RepOrderStatusPageModel VchDetails = new RepOrderStatusPageModel()
            {
                myCompany = myCom,
                mySalesOrderStages = myVch,
                myCustomerProduct = mySORef,
                mySalesPerson = mySPerson,
                myPayDetails = myPayment

            };


            return View("RepOrderStatusConfirmation", VchDetails);
        }

        [HttpGet("Sales/RepOrderStatusRecommend")]
        public IActionResult RepOrderStatusRecommend(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetSalesOrderStagesDetails(Ref);
            var mySORef = GetCustomerProduct(Ref);
            var mySPerson = GetSOSalesPerson(Ref);
            var myPayment = GetSOPaymentDetails(Ref);

            RepOrderStatusPageModel VchDetails = new RepOrderStatusPageModel()
            {
                myCompany = myCom,
                mySalesOrderStages = myVch,
                myCustomerProduct = mySORef,
                mySalesPerson = mySPerson,
                myPayDetails = myPayment

            };


            return View("RepOrderStatusRecommend", VchDetails);
        }

        [HttpGet("Sales/RepOrderStatusReview")]
        public IActionResult RepOrderStatusReview(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetSalesOrderStagesDetails(Ref);
            var mySORef = GetCustomerProduct(Ref);
            var mySPerson = GetSOSalesPerson(Ref);
            var myPayment = GetSOPaymentDetails(Ref);


            RepOrderStatusPageModel VchDetails = new RepOrderStatusPageModel()
            {
                myCompany = myCom,
                mySalesOrderStages = myVch,
                myCustomerProduct = mySORef,
                mySalesPerson = mySPerson,
                myPayDetails = myPayment

            };


            return View("RepOrderStatusReview", VchDetails);
        }

        [HttpGet("Sales/RepOrderStatusApproval")]
		public IActionResult RepOrderStatusApproval(string Ref)
		{
			var myCom = GetComapnyInfo();
			var myVch = GetSalesOrderStagesDetails(Ref);
			var mySORef = GetCustomerProduct(Ref);
			var mySPerson = GetSOSalesPerson(Ref);
            var myPayment = GetSOPaymentDetails(Ref);


            RepOrderStatusPageModel VchDetails = new RepOrderStatusPageModel()
			{
				myCompany = myCom,
				mySalesOrderStages = myVch,
				myCustomerProduct = mySORef,
				mySalesPerson = mySPerson,
                myPayDetails = myPayment

            };


			return View("RepOrderStatusApproval", VchDetails);
		}



       
        public List<SalesOrderStageModel> GetSalesOrderStagesDetails(string Ref)
        {


            List<SalesOrderStageModel> ListOfData = new List<SalesOrderStageModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"
                                                SELECT TOP (100) PERCENT 
                                                    Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status, CreateAt
                                                FROM dbo.TBLSTCORDSTAGE
                                                WHERE Ref = @Ref
                                                ORDER BY CreateAt", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderStageModel MyData = new SalesOrderStageModel();


                    MyData.Ref = rdr["Ref"].ToString();
                    MyData.Originator = rdr["Originator"].ToString();
                    MyData.IssNo = Convert.ToInt32(rdr["IssNo"]);
                    MyData.IssTo = rdr["IssTo"].ToString();
                    MyData.Amount = Convert.ToInt64(rdr["Amount"]);

                    MyData.Answar = rdr["Answar"].ToString();
                    MyData.Notes = rdr["Notes"].ToString();
                    MyData.Status = rdr["Status"].ToString();
                    MyData.CreateAt = Convert.ToDateTime(rdr["CreateAt"]);




                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }


        public List<CustomerProductModel> GetCustomerProduct(string Ref)
        {


            List<CustomerProductModel> ListOfData = new List<CustomerProductModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"
                                                SELECT     TOP (1) dbo.TBLSTC7000253755.Ref, dbo.TBLSTC7000253755.CustID, dbo.TBLSTC7000207990.ProductName
                                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                      dbo.TBLSTC7000207990 ON dbo.TBLSTC7000253755.ItemCode = dbo.TBLSTC7000207990.ItemCode
                                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    CustomerProductModel MyData = new CustomerProductModel();


                    MyData.CustID = rdr["CustID"].ToString();
                    MyData.ProductName = rdr["ProductName"].ToString();
                   


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }


        public List<SalesPersonModel> GetSOSalesPerson(string Ref)
        {


            List<SalesPersonModel> ListOfData = new List<SalesPersonModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"
                                                SELECT     TOP (1) dbo.TBLSTC7000253622.SrName
                                                FROM         dbo.TBLSTC7000253755 INNER JOIN
                                                                      dbo.TBLSTC7000253622 ON dbo.TBLSTC7000253755.SrID = dbo.TBLSTC7000253622.SrID
                                                WHERE     (dbo.TBLSTC7000253755.Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesPersonModel MyData = new SalesPersonModel();


                    MyData.SrName = rdr["SrName"].ToString();
                   




                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }


        public List<PaymentDetail> GetSOPaymentDetails(string Ref)
        {


            List<PaymentDetail> ListOfData = new List<PaymentDetail>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (1) PayMode, PayDate, PayAmount
                                                FROM         dbo.TBLSTC7000253755
                                                WHERE     (Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    PaymentDetail MyData = new PaymentDetail();


                    // Safe conversion for PayAmount (Float to Double/Decimal)
                    MyData.PayAmount = rdr["PayAmount"] != DBNull.Value ? Convert.ToDouble(rdr["PayAmount"]) : 0;

                    // Safe conversion for Nullable PayDate
                    MyData.PayDate = rdr["PayDate"] != DBNull.Value ? Convert.ToDateTime(rdr["PayDate"]) : null;

                    // Safe conversion for Nullable PayMode
                    MyData.PayMode = rdr["PayMode"] != DBNull.Value ? rdr["PayMode"].ToString() : null;


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }






        //***************************************************//
        //******* 4- OrderConfirmation  ********//
        //***************************************************//



        [HttpGet("Sales/OrderConfirmation")]
        public IActionResult OrderConfirmation(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetPendingOrderVoucherList(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("OrderConfirmation", SOVchlList);

        }



        public List<SalesOrderVoucherModel> GetPendingOrderVoucherList(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                    FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (IssTo = N'NSM')", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " : " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            return ListOfVoucher;

        }


        [HttpPost("Sales/OrderConfirmation")]
        public IActionResult SalesOrderApproval(string Ref, DateTime myOpDate, DateTime myClDate,
                                                     string HAPSMenuItem, float amount,
                                                    string remarks, string IssTo, string appType)
        {

            if (!string.IsNullOrEmpty(Ref))
            {

                //  -FindIssueNumber()

                var myIss = FindIssueNumber(Ref);

                // Update Sales Order Table - UpdateIssueNumber()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"UPDATE TBLSTC7000253755 
                                 SET IssNo = @NewIssNo  
                                 WHERE Ref = @RefId AND IssNo = @CurrentIssNo";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@NewIssNo", SqlDbType.Int).Value = myIss + 1;
                        cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = Ref;
                        cmd.Parameters.Add("@CurrentIssNo", SqlDbType.Int).Value = myIss;

                        int rowsAffected = cmd.ExecuteNonQuery();


                    }

                    conn.Close();

                }

                // Update Staus from Active to Null -UpdateApprovalStatus2Null()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"UPDATE TBLSTCORDSTAGE 
                                 SET Status = @Status
                                 WHERE Ref = @RefId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Setting Status = NULL
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = DBNull.Value;

                        cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = Ref;

                        int rowsAffected = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }

                // Update Staus from Answer to Null -UpdateAnswarStatus2Approval()
                if (appType == "Approve")
                {
                    using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                    {
                        conn.Open();

                        string sql = @"UPDATE TBLSTCORDSTAGE 
                                   SET Answar = @Answar 
                                   WHERE Ref = @Ref AND IssNo = @IssNo";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Approved";
                            cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = Ref;
                            cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss;

                            int rows = cmd.ExecuteNonQuery();


                        }

                        conn.Close();
                    }
                }


                // Insert Order Stage table new Information- SaveData2ApprovalStages_Approved()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"INSERT INTO TBLSTCORDSTAGE
                                (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                                VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Ref
                        cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = Ref;

                        if (HAPSMenuItem == "Order Confirmation")
                        {
                            cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = "NSM";
                        }

                        if (HAPSMenuItem == "SO Recommendation")
                        {
                            cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = "General Manager";
                        }

                        if (HAPSMenuItem == "Management Review")
                        {
                            cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = "Management/CEO";
                        }

                        if (HAPSMenuItem == "Order Approval")
                        {
                            cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = "Accounts";
                        }

                        // FullName is NULL
                        cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;

                        // IssNo
                        cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = myIss + 1;

                        // IssTo
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = IssTo;
                        }
                        else
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = "Sales Person";
                        }


                        // Amount
                        cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = amount;

                        // Answar = Rejected
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Pending";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                        }


                        // Notes
                        if (string.IsNullOrWhiteSpace(remarks))
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = DBNull.Value;
                        else
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = remarks;

                        // Status
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                        int rows = cmd.ExecuteNonQuery();

                    }

                    conn.Close();
                }

                //ViewData["Msg"] = string.Format("DO is approved successfully!");


            }



            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetPendingOrderVoucherList(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("OrderConfirmation", SOVchlList);

        }




        public IActionResult UpdateIssueNumber(string refId, int currentIssueNo, int myIssueNo)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"UPDATE TBLSTC7000253755 
                                 SET IssNo = @NewIssNo  
                                 WHERE Ref = @RefId AND IssNo = @CurrentIssNo";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@NewIssNo", SqlDbType.Int).Value = myIssueNo + 1;
                    cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = refId;
                    cmd.Parameters.Add("@CurrentIssNo", SqlDbType.Int).Value = currentIssueNo;

                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                        return Ok("Issue number updated successfully.");
                    else
                        return NotFound("No record updated.");
                }
            }
        }

        //***************************************************//
        //******* 5- SORecommendation   ********//
        //***************************************************//


        [HttpGet("Sales/SORecommendation")]
        public IActionResult SORecommendation(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetPendingOrderSORecommendation(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("SORecommendation", SOVchlList);

        }


        public List<SalesOrderVoucherModel> GetPendingOrderSORecommendation(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                    FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (IssTo = N'General Manager')", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " : " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            return ListOfVoucher;

        }




        //***************************************************//
        //******* 5- ManagementReview  ********//
        //***************************************************//


        [HttpGet("Sales/ManagementReview")]
        public IActionResult ManagementReview(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetPendingOrderMangementReview(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("ManagementReview", SOVchlList);

        }



        public List<SalesOrderVoucherModel> GetPendingOrderMangementReview(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                    FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (IssTo = N'Management/CEO')", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " : " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            return ListOfVoucher;

        }


        //***************************************************//
        //******* 6- OrderApproval ********//
        //***************************************************//





        [HttpGet("Sales/OrderApproval")]
        public IActionResult OrderApproval(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetPendingOrderOrderApproval(myOpDate, myClDate);


            SalesOrderModel SOVchlList = new SalesOrderModel()
            {

                mySOVoucher = myVch

            };

            return View("OrderApproval", SOVchlList);

        }



        public List<SalesOrderVoucherModel> GetPendingOrderOrderApproval(DateTime OpDate, DateTime ClDate)
        {
            List<SalesOrderVoucherModel> ListOfVoucher = new List<SalesOrderVoucherModel>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, BrName, Amount, Originator, IssTo, Answar, IssNo, Status, CustID, BusinessName, ControlAC, Notes
                                                    FROM         dbo.Query_SalesOrder_Stages
                                                WHERE     (Status = N'Active') AND (IssTo = N'Accounts')", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    SalesOrderVoucherModel myDetails = new SalesOrderVoucherModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.Customer = rdr["ControlAC"].ToString() + " : " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.Answar = rdr["Answar"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }

            return ListOfVoucher;

        }

        //***************************************************//
        //******* 7- FieldColection ********//
        //***************************************************//



        [HttpGet("Sales/FieldCollection")]
        public IActionResult FieldCollection(string Ref)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****

            DateTime myDate = DateTime.Now;
            string myVch = create_ref_field_coll(myDate);

            if (!string.IsNullOrEmpty(Ref))
            {


                var model = new SalesOrderModel
                {
                    Branches = GetBranches(),
                    Product = GetProducts(),
                    //ControlAcc = GetControlAcc()
                    areaZoneRef = GetAreaZoneRef(),
                    cashBank = GetCashBank(),
                    myReferance_SO = Ref,
                    myFCVoucherDetails = GetFieldCollectionDetails(Ref),

                    myProductEdit = GetProductForEdit(Ref)
                };

                return View(model);
            }
            else
            {

                var model = new SalesOrderModel
                {
                    Branches = GetBranches(),
                    Product = GetProducts(),
                    //ControlAcc = GetControlAcc()
                    areaZoneRef = GetAreaZoneRef(),
                    cashBank = GetCashBank(),
                    myRefFieldColl = myVch
                };

                return View(model);
            }




        }



        private List<CashBankModel> GetCashBank()
        {
            var list = new List<CashBankModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT AHead From TBLACC110050500 Where   (GStatus = 'AH') AND (TypeID = 6 OR TypeID = 7)Order By SL", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new CashBankModel
                        {
                            CashBank = rdr.GetString(0)
                        });
                    }
                }
            }
            return list;
        }



        private string create_ref_field_coll(DateTime trnDate)
        {
            string prefix = $"FCL-{trnDate:yyyy}/{trnDate:MM}-";
            string newRef = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlTransaction tran = con.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        int nextNumber = 1;

                        using (SqlCommand cmd = new SqlCommand(@"SELECT ISNULL(MAX(CAST(RIGHT(Ref, LEN(Ref) - LEN(@prefix)) AS INT)), 0) + 1
                                                                FROM dbo.TBLFIELDCOLLECT WITH (UPDLOCK, HOLDLOCK)
                                                                 WHERE Ref LIKE @prefix + '%'
                                                                ", con, tran))
                        {
                            cmd.Parameters.AddWithValue("@prefix", prefix);

                            var result = cmd.ExecuteScalar();
                            nextNumber = Convert.ToInt32(result);
                        }

                        // Format with leading zeros (adjust padding as needed)
                        string numberPart = nextNumber.ToString("D3");

                        newRef = prefix + numberPart;

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }

            return newRef;
        }
        private string create_ref_field_collXX(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_SO = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yyyy}";
                myMonth = $"{trnDate:MM}";
                myRef = "FCL-" + myYear + "/" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand(@"SELECT TOP 1 Ref
                                    FROM dbo.TBLFIELDCOLLECT
                                    WHERE Ref LIKE @Ref + '%'
                                    ORDER BY CAST(RIGHT(Ref, 3) AS INT) DESC", con))
                {
                    command.Parameters.AddWithValue("@Ref", myRef);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            //accID = reader.GetInt32(0);
                            myDBRef = reader.GetString(0);
                        }


                    }

                }

                con.Close();

            }
            if (string.IsNullOrEmpty(myDBRef))
            {
                myRef_SO = myRef + "0000";
            }
            else
            {
                myRef_SO = myDBRef;
            }


            return Incr(myRef_SO, 1);

        }






        [HttpPost]
        public async Task<IActionResult> StoreFieldCollection(string editRef, DateTime trnDate, string voucherRef,
                                                                string areaZone, string ControlAcc, string CustName,
                                                               string cashBank, float collAmt, string chNo, string myNote, IFormFile file)
        {




            //***** Checking Whether the Ref is null or Not then delete before edit*******

            if (!string.IsNullOrEmpty(editRef))
            {

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from TBLFIELDCOLLECT  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                var myImgFile = GetImgNameForEdit(editRef);


                // Delete the file from folder if exists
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
                voucherRef = create_ref_field_coll(trnDate);

            }


            //*** This code is for Uploading Image ****
            string myfileName = "";

            if (file != null && file.Length > 0)
            {
                // Ensure "Uploads" folder exists
                string uploadPath = Path.Combine("E:/HAPSUploads");
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                // Generate unique file name
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                myfileName = fileName;


            }


            //***** Inserting Data 2 Table*******

            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO TBLFIELDCOLLECT
                            (Ref, TDate, SrName, ControlAcc, CustID, CashBank, Amount,ChNo,Status,  Notes, ImgName)
                            VALUES (@Ref, @TDate, @SrName, @ControlAcc, @CustID, @CashBank,  @Amount, @ChNo, @Status, @Notes, @ImgName)
                        ", conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", (object?)voucherRef ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TDate", (object?)trnDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@SrName", (object?)username ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ControlAcc", (object?)ControlAcc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CustID", (object?)CustName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CashBank", (object?)cashBank ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Amount", collAmt);
                    cmd.Parameters.AddWithValue("@ChNo", (object?)chNo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Status", (object?)"Pending");
                    cmd.Parameters.AddWithValue("@Notes", (object?)myNote ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ImgName", (object?)myfileName ?? DBNull.Value);

                    cmd.ExecuteNonQuery();
                }

                conn.Close();

                ViewData["Msg"] = string.Format("Collection upadated successfully!");

            }




            DateTime myDate = DateTime.Now;
            string myVch = create_ref_field_coll(myDate);

            var model = new SalesOrderModel
            {
                Branches = GetBranches(),
                Product = GetProducts(),
                //ControlAcc = GetControlAcc()
                areaZoneRef = GetAreaZoneRef(),
                myRefFieldColl = myVch
            };




            return View("FieldCollection", model);
        }



        private string GetImgNameForEdit(string Ref)
        {
            string myImg = "";

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand(@"SELECT     ImgName, Ref  FROM         dbo.TBLFIELDCOLLECT  WHERE     (Ref = @Ref)", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);

                    con.Open();
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        myImg = Convert.ToString(result);
                    }
                }
            }

            return myImg;
        }



        public List<FieldCollectionModel> GetFieldCollectionDetails(string Ref)
        {
            List<FieldCollectionModel> VoucherDetails = new List<FieldCollectionModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, SrName, ControlAcc, CustID, CashBank, Amount, ChNo, ImgName, Status, Remarks, Notes, CreatedAt
                                                FROM         dbo.TBLFIELDCOLLECT
                                                WHERE     (Ref = @Ref)", con);

                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);



                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    FieldCollectionModel myDetails = new FieldCollectionModel();



                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.SrName = rdr["SrName"].ToString();

                    myDetails.ControlAcc = rdr["ControlAcc"].ToString();
                    myDetails.CustID = rdr["CustID"].ToString();
                    myDetails.CashBank = rdr["CashBank"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.ChNo = rdr["ChNo"].ToString();
                    myDetails.ImgName = rdr["ImgName"].ToString();
                    myDetails.Status = rdr["Status"].ToString();
                    myDetails.Remarks = rdr["Remarks"].ToString();
                    myDetails.Notes = rdr["Notes"].ToString();
                    myDetails.CreatedAt = Convert.ToDateTime(rdr["CreatedAt"]);




                    VoucherDetails.Add(myDetails);
                }
                con.Close();

            }

            return VoucherDetails;

        }






        //***************************************************//
        //******* 8- FieldCollectionList ********//
        //***************************************************//


        [HttpGet("Sales/FieldCollectionList")]
        public IActionResult FieldCollectionList(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetFieldCollectionList(myOpDate, myClDate);


            FieldCollectionModel SOVchlList = new FieldCollectionModel()
            {

                myFieldCollList = myVch

            };

            return View("FieldCollectionList", SOVchlList);

        }



        public List<FieldCollectionModel> GetFieldCollectionList(DateTime OpDate, DateTime ClDate)
        {


            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            ViewBag.User = username;

            //**** End of Seession Username ****

            var userLevel = FindUserLevel(username);


            var vouchers = new List<FieldCollectionModel>();

            string query;

            if (userLevel == "Level-01")
            {

                query = @"SELECT     dbo.TBLFIELDCOLLECT.Ref, dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.SrName, dbo.TBLFIELDCOLLECT.ControlAcc, dbo.TBLFIELDCOLLECT.CustID, 
                      dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLFIELDCOLLECT.CashBank, dbo.TBLFIELDCOLLECT.Amount, dbo.TBLFIELDCOLLECT.ChNo, dbo.TBLFIELDCOLLECT.ImgName, 
                                          dbo.TBLFIELDCOLLECT.Status, dbo.TBLFIELDCOLLECT.Remarks, dbo.TBLFIELDCOLLECT.CreatedAt
                    FROM         dbo.TBLFIELDCOLLECT INNER JOIN
                                          dbo.TBLSTCBUYDETLS7 ON dbo.TBLFIELDCOLLECT.CustID = dbo.TBLSTCBUYDETLS7.CustID AND dbo.TBLFIELDCOLLECT.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC
                    WHERE    (dbo.TBLFIELDCOLLECT.SrName = @User) AND  (dbo.TBLFIELDCOLLECT.TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))
                    Order By dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.Ref";

            }
            else
            {

                query = @"SELECT     dbo.TBLFIELDCOLLECT.Ref, dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.SrName, dbo.TBLFIELDCOLLECT.ControlAcc, dbo.TBLFIELDCOLLECT.CustID, 
                      dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLFIELDCOLLECT.CashBank, dbo.TBLFIELDCOLLECT.Amount, dbo.TBLFIELDCOLLECT.ChNo, dbo.TBLFIELDCOLLECT.ImgName, 
                                          dbo.TBLFIELDCOLLECT.Status, dbo.TBLFIELDCOLLECT.Remarks, dbo.TBLFIELDCOLLECT.CreatedAt
                    FROM         dbo.TBLFIELDCOLLECT INNER JOIN
                                          dbo.TBLSTCBUYDETLS7 ON dbo.TBLFIELDCOLLECT.CustID = dbo.TBLSTCBUYDETLS7.CustID AND dbo.TBLFIELDCOLLECT.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC
                    WHERE     (dbo.TBLFIELDCOLLECT.TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))
                    Order By dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.Ref";

            }


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = username;

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);

                con.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        vouchers.Add(new FieldCollectionModel
                        {
                            Ref = rdr["Ref"].ToString(),
                            TDate = Convert.ToDateTime(rdr["TDate"]),
                            CustID = rdr["ControlAcc"].ToString() + " " + rdr["BusinessName"].ToString(),
                            Amount = Convert.ToInt64(rdr["Amount"]),
                            ImgName = rdr["ImgName"].ToString(),
                            Status = rdr["Status"].ToString(),
                            Remarks = rdr["Remarks"].ToString(),
                        });
                    }
                }
            }

            return vouchers;
        }

        public List<FieldCollectionModel> GetFieldCollectionListXXX(DateTime OpDate, DateTime ClDate)
        {


            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            ViewBag.User = username;

            //**** End of Seession Username ****

            var userLevel = FindUserLevel(username);



            List<FieldCollectionModel> ListOfVoucher = new List<FieldCollectionModel>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.TBLFIELDCOLLECT.Ref, dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.SrName, dbo.TBLFIELDCOLLECT.ControlAcc, dbo.TBLFIELDCOLLECT.CustID, 
                      dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLFIELDCOLLECT.CashBank, dbo.TBLFIELDCOLLECT.Amount, dbo.TBLFIELDCOLLECT.ChNo, dbo.TBLFIELDCOLLECT.ImgName, 
                                          dbo.TBLFIELDCOLLECT.Status, dbo.TBLFIELDCOLLECT.Remarks, dbo.TBLFIELDCOLLECT.CreatedAt
                    FROM         dbo.TBLFIELDCOLLECT INNER JOIN
                                          dbo.TBLSTCBUYDETLS7 ON dbo.TBLFIELDCOLLECT.CustID = dbo.TBLSTCBUYDETLS7.CustID AND dbo.TBLFIELDCOLLECT.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC
                    WHERE     (dbo.TBLFIELDCOLLECT.TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))
                    Order By dbo.TBLFIELDCOLLECT.TDate, dbo.TBLFIELDCOLLECT.Ref", con);

                con.Open();

                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                cmd.Parameters.AddWithValue("@ClDate", ClDate);


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    FieldCollectionModel myDetails = new FieldCollectionModel();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.CustID = rdr["ControlAcc"].ToString() + " " + rdr["BusinessName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                    myDetails.ImgName = rdr["ImgName"].ToString();
                    myDetails.Status = rdr["Status"].ToString();
                    myDetails.Remarks = rdr["Remarks"].ToString();

                    ListOfVoucher.Add(myDetails);
                }
                con.Close();

            }



            return ListOfVoucher;

        }




        public IActionResult DeleteFieldCollection(string Ref, DateTime myOpDate, DateTime myClDate)
        {

            string? fileName = null;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                // 1. Get image name for the record
                using (SqlCommand cmd = new SqlCommand("SELECT ImgName FROM TBLFIELDCOLLECT WHERE Ref = @Ref", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        fileName = result.ToString();
                    }
                }

                // 2. Delete record from DB
                using (SqlCommand cmd = new SqlCommand("DELETE FROM TBLFIELDCOLLECT  WHERE Ref = @Ref", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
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



            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****



            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myVch = GetFieldCollectionList(myOpDate, myClDate);


            FieldCollectionModel SOVchlList = new FieldCollectionModel()
            {

                myFieldCollList = myVch

            };

            return View("FieldCollectionList", SOVchlList);


        }


        [HttpGet("Sales/RepFieldCollVoucher")]
        public IActionResult RepFieldCollVoucher(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetFieldCollVoucherDetails(Ref);



            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myFieldCollVoucher = myVch,



            };


            return View("RepFieldCollVoucher", VchDetails);
        }

        public List<FieldCollectionModel> GetFieldCollVoucherDetails(string Ref)
        {


            List<FieldCollectionModel> ListOfData = new List<FieldCollectionModel>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, SrName, ControlAcc, CustID, Amount, ChNo, CashBank, 
                                                ImgName, Status, Remarks, Notes, CreatedAt   
                                                FROM         dbo.TBLFIELDCOLLECT  WHERE     (Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    FieldCollectionModel MyData = new FieldCollectionModel();


                    MyData.Ref = rdr["Ref"].ToString();
                    MyData.TDate = Convert.ToDateTime(rdr["TDate"]);
                    MyData.SrName = rdr["SrName"].ToString();
                    MyData.ControlAcc = rdr["ControlAcc"].ToString();
                    MyData.CustID = rdr["CustID"].ToString();
                    MyData.Amount = Convert.ToInt64(rdr["Amount"]);
                    MyData.ChNo = rdr["ChNo"].ToString();
                    MyData.CashBank = rdr["CashBank"].ToString();
                    MyData.Status = rdr["Status"].ToString();
                    MyData.Notes = rdr["Notes"].ToString();
                    MyData.CreatedAt = Convert.ToDateTime(rdr["CreatedAt"]);

                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }



        //***************************************************//
        //******* 9- TourExpenses ********//
        //***************************************************//




        public IActionResult TourExpenses(string Ref, int vrSL)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****

            DateTime myDate = DateTime.Now;

            var userLevel = FindUserLevel(username);

            var myAlow = GetTourAllowances(username);


            if (!string.IsNullOrEmpty(Ref))
            {
                var myTExp = GetTourExpensesForEdit(Ref, vrSL);

                SalesOrderModel AccVchlList = new SalesOrderModel()
                {

                    myTourExpVoucher = myTExp,
                    dailyAllowance = myAlow


                };

                return View("TourExpenses", AccVchlList);
            }
            else
            {

                string myVch_Tour_Ref = create_ref_tour_expenses(myDate, username);

                var myIssNo = FindTourIssueNumber(myVch_Tour_Ref);

                var myTotalExp = FindTourTotalIDExp(myVch_Tour_Ref);

                SalesOrderModel AccVchlList = new SalesOrderModel()
                {
                    myRefTourExp = myVch_Tour_Ref,
                    myTourIssueNo = myIssNo,
                    myTourIDExpenses = myTotalExp,
                    dailyAllowance = myAlow


                };


                return View("TourExpenses", AccVchlList);
            }

           



        }


        public List<TourAllowance> GetTourAllowancesXX(string userLevel)
        {
            var listOfVoucher = new List<TourAllowance>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query = @"SELECT     Allowances, UserLevel
                                FROM         dbo.TBLTOURALLANCE
                                WHERE     (UserLevel = @userLevel)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@userLevel", userLevel);
                 
                    cmd.CommandType = CommandType.Text;

                    con.Open();
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var myDetails = new TourAllowance
                            {
                                UserLevel = rdr["UserLevel"].ToString(),
                                Allowances = Convert.ToInt64(rdr["Allowances"])

                            };

                            listOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            return listOfVoucher;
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

            return listOfVoucher;
        }


        public List<TourExpense> GetTourExpensesForEdit(string Ref, int VrSL)
        {
            var listOfVoucher = new List<TourExpense>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                string query = @"SELECT     TourPerson, ExpType, VrSL, Ref, TDate, ModeType, Description, FrmDate, ToDate, Amount, Narrations, Status, VchMode, ImgName, AccStatus
                                FROM         dbo.comTourExpensesDetails
                                WHERE     (Ref = @Ref) AND (VrSL = @VrSL)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Ref", Ref);
                    cmd.Parameters.AddWithValue("@VrSL", VrSL);
                    cmd.CommandType = CommandType.Text;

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
                                VchMode = rdr["VchMode"]?.ToString()
                            };

                            listOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            return listOfVoucher;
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


        public double FindTourTotalIDExp(string reference)
        {
            double myExp = 0;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT Sum(Amount) AS Amount FROM comTourExpensesDetails WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myExp = Convert.ToInt32(result);
                    }
                }
            }

            return myExp;
        }


        private string create_ref_tour_expenses(DateTime trnDate, string UserName)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_Tour = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yyyy}";
                myMonth = $"{trnDate:MM}";
                myRef = UserName + "-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM  dbo.comTourExpensesDetails   WHERE Ref LIKE '%' + @Ref + '%' AND VchMode ='Close'", con))
                {
                    command.Parameters.AddWithValue("@Ref", myRef);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            //accID = reader.GetInt32(0);
                            myDBRef = reader.GetString(0);
                        }


                    }

                }

                con.Close();

            }


            if (string.IsNullOrEmpty(myDBRef))
            {
                myRef_Tour = myRef + "000";
            }
            else
            {
                myRef_Tour = myDBRef;
            }


            return Incr(myRef_Tour, 1);

        }



        [HttpPost]
        public async Task<IActionResult> StoreTourExpenses([FromForm] List<TourExpense> tourExpTravel, IFormFile? file, string editRef, DateTime trnDate, int my_VrSL)
        {
            if (tourExpTravel == null || tourExpTravel.Count == 0)
                return BadRequest("No expense data received.");

            var username = HttpContext.Session.GetString("Username");
            var userID = FindUserId(username);

            if (!string.IsNullOrEmpty(editRef))
            {

                //TempData["Msg"] = my_VrSL;


                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from comTourExpensesDetails  where (Ref = @Ref) And (VrSL = @VrSL)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);
                    cmd.Parameters.AddWithValue("@VrSL", my_VrSL);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                var myImgFile = GetTourImgNameForEdit(editRef, my_VrSL);

               

                // Delete the file from folder if exists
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



            //*** This code is for Uploading Image ****
            string myfileName = "";

            if (file != null && file.Length > 0)
            {
                // Ensure "Uploads" folder exists
                string uploadPath = Path.Combine("E:/HAPSUploads");
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                // Generate unique file name
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                myfileName = fileName;


            }





            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                int myVrSL = GetMaxVrSL(editRef);
                myVrSL = myVrSL + 1;

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var model in tourExpTravel)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO comTourExpensesDetails
                        (UserID, ExpType, VrSL, Ref, TDate, ModeType, Description, FrmDate, ToDate, 
                         Amount, Narrations, Status,VchMode, ImgName, ExpID, ControlAccID, BusID, NewDLR, NewDLRAddress)
                        VALUES
                        (@UserID, @ExpType, @VrSL, @Ref, @TDate, @ModeType, @Description, @FrmDate, @ToDate,
                         @Amount, @Narrations, @Status, @VchMode,@ImgName, @ExpID, @ControlAccID, @BusID, @NewDLR, @NewDLRAddress)", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@UserID", (object?)userID ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ExpType", (object?)model.ExpType ?? DBNull.Value);
                                if (my_VrSL != 0)
                                {
                                    cmd.Parameters.AddWithValue("@VrSL", my_VrSL);
                                }
                                else
                                {
                                    cmd.Parameters.AddWithValue("@VrSL", myVrSL);
                                }
                                    
                                cmd.Parameters.AddWithValue("@Ref", (object?)editRef ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@TDate", (object?)model.TDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ModeType", (object?)model.ModeType ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Description", (object?)model.Description ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@FrmDate", (object?)model.FrmDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ToDate", (object?)model.ToDate ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Amount", model.Amount);
                                cmd.Parameters.AddWithValue("@Narrations", (object?)model.Narrations ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Status", (object?)"Pending");
                                cmd.Parameters.AddWithValue("@VchMode", (object?)"Open");
                                cmd.Parameters.AddWithValue("@ImgName", (object?)myfileName ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ExpID", (object?)model.ExpID ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ControlAccID", (object?)model.ControlAccID ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@BusID", (object?)model.BusID ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@NewDLR", (object?)model.NewDLR ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@NewDLRAddress", (object?)model.NewDLRAddress ?? DBNull.Value);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return Ok(new { message = "Tour Expenses inserted successfully." });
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

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand(@"SELECT     ImgName
                                                        FROM         dbo.comTourExpensesDetails
                                                        WHERE     (Ref = @Ref) AND (VrSL = @vrSL)", con))
                {
                    cmd.Parameters.AddWithValue("@Ref", editRef);
                    cmd.Parameters.AddWithValue("@vrSL", my_VrSL);

                    con.Open();
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        myImg = Convert.ToString(result);
                    }
                }
            }

            return myImg;
        }



        private int GetMaxVrSL(string Ref)
        {
            int vrSL = 0;


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(vrSL) AS Id  FROM dbo.comTourExpensesDetails Where (Ref=@Ref)", con))
                {

                    command.Parameters.AddWithValue("@Ref", Ref);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            vrSL = reader.GetInt32(0);
                        }
                        else 
                        { 
                            vrSL = 0;
                        }

                        //patient.Code = reader.GetString(1);
                    }

                }

                con.Close();

            }

            return vrSL;
        }



        public IActionResult SaveDataToTourApprovalStagesPending(string refModal, int issueNo, double totalIDExp, string myNoteModal)
        {

            // This code is for get user and increase level one step ahead
            var username = HttpContext.Session.GetString("Username");
            var userID = FindUserId(username);

            var userStage = FindUserSatage(userID);
            if(userStage == null)
            {
                // Store message in TempData instead of returning JSON
                TempData["MsgAlert"] = "Approval matrix not found for user.";
                return RedirectToAction("TourExpensesList", "Sales"); // redirect back to the page with the form
            }

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"INSERT INTO comTourExpensesLog
                            (Ref, IssNo, AppID, SubmitID, Amount, Stages, Status, Answer, Remarks)
                            VALUES (@Ref, @IssNo, @AppID, @SubmitID, @Amount, @Stages, @Status, @Answer, @Remarks)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = refModal;
                    cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = issueNo + 1;
                    cmd.Parameters.Add("@AppID", SqlDbType.Int).Value = userID;
                    cmd.Parameters.Add("@SubmitID", SqlDbType.Int).Value = userID;
                    cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = totalIDExp;
                    cmd.Parameters.Add("@Stages", SqlDbType.NChar).Value = userStage;
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Pending";
                    cmd.Parameters.Add("@Answer", SqlDbType.NChar).Value = "Submit";
                    cmd.Parameters.Add("@Remarks", SqlDbType.NChar).Value = myNoteModal ?? (object)DBNull.Value;
                    

                    cmd.ExecuteNonQuery();
                }
            }

            UpdateTourVoucherModeToClose(refModal);


            // ✅ Use TempData instead of ViewData
            TempData["MsgSuccess"] = "Tour status updated successfully !!";

            // ✅ Redirect after successful save
            return RedirectToAction("TourExpensesList", "Sales");
        }



        [HttpPost]
        public IActionResult SaveDataToTourApprovalStagesPendingXXX(  string refModal, int issueNo, double totalIDExp, string myNoteModal)
        {

         

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"INSERT INTO TBLTOURVHSTAGE
                            (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                            VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = refModal;
                    cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = HttpContext.Session.GetString("Username"); 
                    cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;
                    cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = issueNo + 1;
                    cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = "Level-02";
                    cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = totalIDExp;
                    cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Pending";
                    cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = myNoteModal ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                    cmd.ExecuteNonQuery();
                }
            }

            UpdateTourVoucherModeToClose(refModal);


            // ✅ Use TempData instead of ViewData
            TempData["Msg"] = "Tour status updated successfully !!";

            // ✅ Redirect after successful save
            return RedirectToAction("TourExpenses", "Sales");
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



        //***************************************************//
        //******* 10- TourExpenses List********//
        //***************************************************//




        public IActionResult TourExpensesList(DateTime myOpDate, DateTime myClDate)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****

            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }

            var myVch = GetTourExpensesList(myOpDate, myClDate, username);

           

 

             TourExpense VchlList = new TourExpense()
            {

                myTourExplList = myVch,
                

            };

            return View("TourExpensesList", VchlList);


        }

       


        public List<TourExpense> GetTourExpensesList(DateTime OpDate, DateTime ClDate, string UserName)
        {
            List<TourExpense> ListOfVoucher = new List<TourExpense>();

            if (UserName == "Admin")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     TourPerson, Ref, TDate, Amount, Status, VchMode
                                        FROM         dbo.vwTourExpensesVoucher
                                        WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))", con);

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
                        myDetails.TourPerson = rdr["TourPerson"].ToString();
                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Status = rdr["Status"].ToString();
                        myDetails.VchMode = rdr["VchMode"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }
            else 
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {


                    SqlCommand cmd = new SqlCommand(@"SELECT     TourPerson, Ref, TDate, Amount, Status, VchMode
                                        FROM         dbo.vwTourExpensesVoucher
                                        WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (TourPerson = @UserName)", con);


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
                        myDetails.TourPerson = rdr["TourPerson"].ToString();
                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Status = rdr["Status"].ToString();
                        myDetails.VchMode = rdr["VchMode"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }



            return ListOfVoucher;

        }




		[HttpGet]
		public JsonResult GetTourVrSLFroEdit(string Ref)
		{
			List<TourExpense> ListOfVoucher = new List<TourExpense>();

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT VrSL FROM dbo.comTourExpensesDetails WHERE Ref = @Ref", con);
				cmd.Parameters.AddWithValue("@Ref", Ref);
				con.Open();

				SqlDataReader rdr = cmd.ExecuteReader();
				while (rdr.Read())
				{
					ListOfVoucher.Add(new TourExpense
					{
						VrSL = Convert.ToInt32(rdr["VrSL"])
					});
				}
				con.Close();
			}

			return Json(ListOfVoucher);
		}






		[HttpGet("Sales/RepTourExpVoucher")]
        public IActionResult RepTourExpVoucher(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetTourExpVoucherDetails(Ref);



            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myTourExpVoucher = myVch



            };


            return View("RepTourExpVoucher", VchDetails);
        }

        [HttpGet("Sales/RepTourExpBill")]
        public IActionResult RepTourExpBill(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetTourExpVoucherDetails(Ref);



            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myTourExpVoucher = myVch



            };


            return View("RepTourExpBill", VchDetails);
        }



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



        public IActionResult DeleteTourExpVoucher(string Ref, DateTime myOpDate, DateTime myClDate, int my_VrSL)
        {

            string? fileName = null;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                // 1. Get image name for the record
                using (SqlCommand cmd = new SqlCommand("SELECT ImgName FROM comTourExpensesDetails WHERE Ref = @Ref and VrSL = @VrSL", con))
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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM comTourExpensesDetails  WHERE Ref = @Ref And VrSl = @VrSL", con))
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


            TempData["Msg"] = "Item has been deleted successfully !!";



            return RedirectToAction("TourExpensesList", "Sales");


        }



     

        [HttpGet]
        public IActionResult FindTourExpensesType(string reference, int mySL)
        {
           string myExpType = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                string query = "SELECT  ExpType  FROM   dbo.comTourExpensesDetails  WHERE     (Ref = @Ref) AND (VrSL = @mySL)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Ref", reference);
                    cmd.Parameters.AddWithValue("@mySL", mySL);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                        myExpType = Convert.ToString(result);
                }
            }

            return Json(myExpType);
        }


        // Store your connection string securely, ideally retrieved via IConfiguration
        private readonly string _uploadFolder = @"E:\HAPSUploads";

        [HttpPost]
        public IActionResult DeleteTourExpenses(string refId)
        {
            if (string.IsNullOrEmpty(refId))
            {
                return Json(new { success = false, message = "Invalid reference ID provided." });
            }

            List<string> imageNames = new List<string>();

            try
            {
                // Step 1: Retrieve all image names matching the Ref from SQL Server 2005
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    string selectQuery = "SELECT ImgName FROM comTourExpensesDetails WHERE Ref = @Ref";

                    using (SqlCommand cmd = new SqlCommand(selectQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Ref", refId);
                        conn.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                if (reader["ImgName"] != DBNull.Value)
                                {
                                    imageNames.Add(reader["ImgName"].ToString());
                                }
                            }
                        }
                    }

                    // Step 2: Loop and delete the physical image files from E:\HAPSUploads
                    foreach (string imgName in imageNames)
                    {
                        if (!string.IsNullOrWhiteSpace(imgName))
                        {
                            string fullPath = Path.Combine(_uploadFolder, imgName);

                            // Check if file exists on disk before attempting deletion
                            if (System.IO.File.Exists(fullPath))
                            {
                                System.IO.File.Delete(fullPath);
                            }
                        }
                    }



                    // Step 3: Delete all records matching the Ref from comTourExpensesLog
                    string deleteQueryApp = "DELETE FROM comTourExpensesLog WHERE Ref = @Ref";

                    using (SqlCommand deleteCmd = new SqlCommand(deleteQueryApp, conn))
                    {
                        deleteCmd.Parameters.AddWithValue("@Ref", refId);
                        deleteCmd.ExecuteNonQuery();
                    }


                 
                    // Step 4: Delete all records matching the Ref from comTourExpensesDetails
                    string deleteQuery = "DELETE FROM comTourExpensesDetails WHERE Ref = @Ref";

                    using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn))
                    {
                        deleteCmd.Parameters.AddWithValue("@Ref", refId);
                        int rowsAffected = deleteCmd.ExecuteNonQuery();

                        return Json(new { success = true, message = $"{rowsAffected} records and associated images deleted successfully." });
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the exception details here for production troubleshooting
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }


        //***************************************************//
        //******* 11- Sales Report Filter ********//
        //***************************************************//


        public IActionResult RepSalesFilter(DateTime f_date, DateTime t_date, string option, string branch)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myCom = GetComapnyInfo();
            var myArea = GetAreaZoneRef();
            var myPrd = GetProducts();
            var myLOB = GetLineOfBusiness();

            //var myJrl = GetAllJournal(f_date, t_date, option, branch);

            SalesOrderModel AccVchlList = new SalesOrderModel()
            {
                myCompany = myCom,
                areaZoneRef = myArea,
                Product = myPrd,
                myLineOfBusiness = myLOB

            };

            return View("RepSalesFilter", AccVchlList);
        }


        private List<BussinessIDModel> GetLineOfBusiness()
        {
            var list = new List<BussinessIDModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT Bus_ID, Bus_Name  FROM  dbo.TBLSTC7000253766", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new BussinessIDModel
                        {

                            Bus_ID = rdr.GetInt32(0),
                            Bus_Name = rdr.GetString(1)


                        });
                    }
                }
            }
            return list;
        }


        public JsonResult GetAllCustomer(string srName, string productName, string refNo)
        {
            var username = HttpContext.Session.GetString("Username");

            var contrlacc = new List<CustomerInfoModel>();


            var userLevel = FindUserLevel(username);

            if (userLevel == "Level-02" || userLevel == "Level-03" || userLevel == "Level-04" || userLevel == "Level-05" || userLevel == "Level-06")

            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.TBLSTCBUYDETLS7.CustID, dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCAREAALLO.ControlAcc, dbo.TBLSTCBUYDETLS7.ProductName, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                      dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                WHERE      (dbo.TBLSTCBUYDETLS7.ProductName = @ProductName) AND (dbo.TBLSTCAREAALLO.Ref = @RefNo)
                                                ORDER BY ControlAcc", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@ProductName", productName);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new CustomerInfoModel
                        {
                            CustID = reader["CustID"].ToString(),
                            BusinessName = reader["BusinessName"].ToString(),
                            ControlAC = reader["ControlAcc"].ToString()
                        });
                    }



                }
            }
            else
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.TBLSTCBUYDETLS7.CustID, dbo.TBLSTCBUYDETLS7.BusinessName, dbo.TBLSTCAREAALLO.ControlAcc, dbo.TBLSTCBUYDETLS7.ProductName, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                      dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                      dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                WHERE     (dbo.TBLSTC7000253622.SrName = @SrName) AND (dbo.TBLSTCBUYDETLS7.ProductName = @ProductName) AND (dbo.TBLSTCAREAALLO.Ref = @RefNo)
                                                ORDER BY ControlAcc", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@ProductName", productName);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new CustomerInfoModel
                        {
                            CustID = reader["CustID"].ToString(),
                            BusinessName = reader["BusinessName"].ToString(),
                            ControlAC = reader["ControlAcc"].ToString()



                        });
                    }



                }
            }


            return Json(contrlacc);
        }




        [HttpGet]
        public IActionResult GetAreaZoneRef2()
        {
            var list = new List<AreaZoneModel>();
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT DISTINCT Ref FROM dbo.TBLSTCAREAALLO Where Status ='Yes'", conn))
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new AreaZoneModel
                        {
                            AreaRef = rdr.GetString(0)
                        });
                    }
                }
            }

            return Json(list); // This returns JSON
        }



        //***************************************************//
        //******* 12- Sales Report ********//
        //***************************************************//


        [HttpGet("Sales/RepSalesLedger")]
        public IActionResult RepSalesLedger(string CustID, DateTime f_date, DateTime t_date)
        {
            var myCom = GetComapnyInfo();
            var myCustLed = LoadCustomerLedgerReport(CustID, f_date, t_date);



            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                myCustomerLedger = myCustLed,



            };


            return View("RepSalesLedger", VchDetails);
        }



        public JsonResult GetControlAccByBusiness(string srName, int busID, string refNo)
        {
            var username = HttpContext.Session.GetString("Username");

            var contrlacc = new List<ControlAccModel>();

            var userLevel = FindUserLevel(username);

            if (userLevel == "Level-02" ||  userLevel == "Level-03" || userLevel == "Level-04" || userLevel == "Level-05" || userLevel == "Level-06")
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT TOP (100) PERCENT dbo.TBLSTCAREAALLO.ControlAcc AS AHead, dbo.TBLSTCBUYDETLS7.Bus_ID, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                    FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                          dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                          dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                    WHERE     (dbo.TBLSTCAREAALLO.Ref = @RefNo) AND (dbo.TBLSTCBUYDETLS7.Bus_ID = @busID)
                                                    ORDER BY AHead", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@busID", busID);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new ControlAccModel
                        {
                            AHead = reader["AHead"].ToString(),


                        });
                    }



                }
            }
            else
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();


                    SqlCommand cmd = new SqlCommand(@"SELECT DISTINCT TOP (100) PERCENT dbo.TBLSTCAREAALLO.ControlAcc AS AHead, dbo.TBLSTCBUYDETLS7.Bus_ID, dbo.TBLSTCAREAALLO.SrID, dbo.TBLSTC7000253622.SrName
                                                    FROM         dbo.TBLSTCAREAALLO INNER JOIN
                                                                          dbo.TBLSTCBUYDETLS7 ON dbo.TBLSTCAREAALLO.ControlAcc = dbo.TBLSTCBUYDETLS7.ControlAC INNER JOIN
                                                                          dbo.TBLSTC7000253622 ON dbo.TBLSTCAREAALLO.SrID = dbo.TBLSTC7000253622.SrID
                                                    WHERE     (dbo.TBLSTCAREAALLO.Ref = @RefNo) AND (dbo.TBLSTCBUYDETLS7.Bus_ID = @BusID) AND (dbo.TBLSTC7000253622.SrName = @SrName)
                                                    ORDER BY AHead", conn);

                    cmd.Parameters.AddWithValue("@SrName", srName);
                    cmd.Parameters.AddWithValue("@busID", busID);
                    cmd.Parameters.AddWithValue("@RefNo", refNo);

                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        contrlacc.Add(new ControlAccModel
                        {
                            AHead = reader["AHead"].ToString(),


                        });
                    }



                }
            }


            return Json(contrlacc);
        }


        public List<CustomerLedger> LoadCustomerLedgerReport(string CustID, DateTime fromDate, DateTime toDate)
        {
            List<CustomerLedger> ListOfCustomer = new List<CustomerLedger>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SPSALE78LEDGER", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@CustID", SqlDbType.VarChar, 50).Value = CustID;
                    cmd.Parameters.Add("@OpeningDate", SqlDbType.DateTime).Value = fromDate;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = toDate;

                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            CustomerLedger myCustomer = new CustomerLedger
                            {
                                TDate = rdr["TDate"] != DBNull.Value ? Convert.ToDateTime(rdr["TDate"]) : DateTime.MinValue,
                                Ref = rdr["Ref"]?.ToString() ?? string.Empty,
                                ItemCode = rdr["ItemCode"]?.ToString() ?? string.Empty,
                                ItemName = rdr["ItemName"]?.ToString() ?? string.Empty,
                                Qty = rdr["Qty"] != DBNull.Value ? Convert.ToDecimal(rdr["Qty"]) : 0,
                                Rate = rdr["Rate"] != DBNull.Value ? Convert.ToDecimal(rdr["Rate"]) : 0,
                                Discount = rdr["Discount"] != DBNull.Value ? Convert.ToDecimal(rdr["Discount"]) : 0,
                                Amount = rdr["Amount"] != DBNull.Value ? Convert.ToDecimal(rdr["Amount"]) : 0,
                                VAT = rdr["VAT"] != DBNull.Value ? Convert.ToDecimal(rdr["VAT"]) : 0,
                                GrossDiscount = rdr["GrossDiscount"] != DBNull.Value ? Convert.ToDecimal(rdr["GrossDiscount"]) : 0,
                                Narration = rdr["Narration"]?.ToString(),
                                ControlAcc = rdr["ControlAcc"]?.ToString() ?? string.Empty,
                                CustID = rdr["CustID"]?.ToString() ?? string.Empty,
                                CustName = rdr["CustName"]?.ToString() ?? string.Empty
                            };

                            ListOfCustomer.Add(myCustomer);
                        }
                    }
                }


                return ListOfCustomer;
            }


        }



        [HttpGet("Sales/RepSalesPosition")]
        public IActionResult RepSalesPosition(int businessId, string areaRef,
                                                  DateTime f_date, DateTime t_date, DateTime comOPDate, string controlAcc)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


          

            var myCom = GetComapnyInfo();
            //var myVch = GetSalesVoucherDetails(Ref);
            //var myCustPos = LoadCustomerPositionReport(businessId, areaRef, f_date, t_date, comOPDate, username);

            var myCustPos = new List<CustomerPosition>();

            if (controlAcc == null)
            {
                myCustPos = LoadCustomerPositionReport(businessId, areaRef, f_date, t_date, comOPDate, username);
            }
            else
            {
                myCustPos = LoadCustomerPositionReport2(businessId, areaRef, f_date, t_date, comOPDate, username, controlAcc);
            }


            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                //myVoucherDetails = myVch,
                myCustomerPosition = myCustPos


            };


            return View("RepSalesPosition", VchDetails);
        }





        public List<CustomerPosition> LoadCustomerPositionReport(int businessId, string areaRef,
                                            DateTime fromDate, DateTime toDate, DateTime comOPDate, string myUser)
        {
            List<CustomerPosition> ListOfCustomer = new List<CustomerPosition>();

            var username = HttpContext.Session.GetString("Username");
            var userLevel = FindUserLevel(username);


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SPSALE76650355", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 280;

                    cmd.Parameters.Add("@BrID", SqlDbType.Int).Value = 0;
                    cmd.Parameters.Add("@Bus_ID", SqlDbType.Int).Value = businessId;
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = areaRef;

                    if (userLevel == "Level-02" || userLevel == "Level-03" || userLevel == "Level-04" || userLevel == "Level-05" || userLevel == "Level-06")
                    { cmd.Parameters.Add("@SalesPerson", SqlDbType.NChar).Value = "XX"; }
                    else
                    { cmd.Parameters.Add("@SalesPerson", SqlDbType.NChar).Value = myUser; }

                    cmd.Parameters.Add("@YearOpDate", SqlDbType.DateTime).Value = comOPDate;
                    cmd.Parameters.Add("@OpeningDate", SqlDbType.DateTime).Value = fromDate;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = toDate;

                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            CustomerPosition myCustomer = new CustomerPosition();

                            myCustomer.Bus_ID = rdr["Bus_ID"] != DBNull.Value ? Convert.ToInt32(rdr["Bus_ID"]) : 0;
                            myCustomer.Bus_Name = rdr["Bus_Name"]?.ToString();
                            myCustomer.SalesPerson = rdr["SalesPerson"]?.ToString();
                            myCustomer.SPDesignation = rdr["SPDesignation"]?.ToString();
                            myCustomer.ZoneName = rdr["ZoneName"]?.ToString();
                            myCustomer.ControlAcc = rdr["ControlAcc"]?.ToString();
                            myCustomer.CustID = rdr["CustID"]?.ToString();
                            myCustomer.CustName = rdr["CustName"]?.ToString();

                            myCustomer.Qty = rdr["Qty"] != DBNull.Value ? Convert.ToSingle(rdr["Qty"]) : 0;
                            myCustomer.Opening = rdr["Opening"] != DBNull.Value ? Convert.ToSingle(rdr["Opening"]) : 0;
                            myCustomer.Sales = rdr["Sales"] != DBNull.Value ? Convert.ToSingle(rdr["Sales"]) : 0;
                            myCustomer.Coll = rdr["Coll"] != DBNull.Value ? Convert.ToSingle(rdr["Coll"]) : 0;
                            myCustomer.YTD = rdr["YTD"] != DBNull.Value ? Convert.ToSingle(rdr["YTD"]) : 0;

                            ListOfCustomer.Add(myCustomer);
                        }
                    }
                }
            }

            return ListOfCustomer;
        }



        public List<CustomerPosition> LoadCustomerPositionReport2(int businessId, string areaRef,
                                          DateTime fromDate, DateTime toDate, DateTime comOPDate, string myUser, string controlAcc)
        {
            List<CustomerPosition> ListOfCustomer = new List<CustomerPosition>();


            var username = HttpContext.Session.GetString("Username");
            var userLevel = FindUserLevel(username);


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SPSALE76650356", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@BrID", SqlDbType.Int).Value = 0;
                    cmd.Parameters.Add("@Bus_ID", SqlDbType.Int).Value = businessId;
                    cmd.Parameters.Add("@ControlAcc", SqlDbType.NChar).Value = controlAcc;
                    cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = areaRef;

                    if (userLevel == "Level-02" ||  userLevel == "Level-03" || userLevel == "Level-04" || userLevel == "Level-05" || userLevel == "Level-06")
                    { cmd.Parameters.Add("@SalesPerson", SqlDbType.NChar).Value = "XX"; }
                    else
                    { cmd.Parameters.Add("@SalesPerson", SqlDbType.NChar).Value = myUser; }

                    cmd.Parameters.Add("@YearOpDate", SqlDbType.DateTime).Value = comOPDate;
                    cmd.Parameters.Add("@OpeningDate", SqlDbType.DateTime).Value = fromDate;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = toDate;

                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            CustomerPosition myCustomer = new CustomerPosition();

                            myCustomer.Bus_ID = rdr["Bus_ID"] != DBNull.Value ? Convert.ToInt32(rdr["Bus_ID"]) : 0;
                            myCustomer.Bus_Name = rdr["Bus_Name"]?.ToString();
                            myCustomer.SalesPerson = rdr["SalesPerson"]?.ToString();
                            myCustomer.SPDesignation = rdr["SPDesignation"]?.ToString();
                            myCustomer.ZoneName = rdr["ZoneName"]?.ToString();
                            myCustomer.ControlAcc = rdr["ControlAcc"]?.ToString();
                            myCustomer.CustID = rdr["CustID"]?.ToString();
                            myCustomer.CustName = rdr["CustName"]?.ToString();

                            myCustomer.Qty = rdr["Qty"] != DBNull.Value ? Convert.ToSingle(rdr["Qty"]) : 0;
                            myCustomer.Opening = rdr["Opening"] != DBNull.Value ? Convert.ToSingle(rdr["Opening"]) : 0;
                            myCustomer.Sales = rdr["Sales"] != DBNull.Value ? Convert.ToSingle(rdr["Sales"]) : 0;
                            myCustomer.Coll = rdr["Coll"] != DBNull.Value ? Convert.ToSingle(rdr["Coll"]) : 0;
                            myCustomer.YTD = rdr["YTD"] != DBNull.Value ? Convert.ToSingle(rdr["YTD"]) : 0;

                            ListOfCustomer.Add(myCustomer);
                        }
                    }
                }
            }

            return ListOfCustomer;
        }


        //***************************************************//
        //******* 13- Inventory Report Filter ********//
        //***************************************************//




        [HttpGet("Sales/RepInventoryFilter")]
        public IActionResult RepInventoryFilter(DateTime f_date, DateTime t_date, string option, string branch)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;




            var myCom = GetComapnyInfo();
            var myArea = GetAreaZoneRef();
            var myPrd = GetProducts();
            var myLOB = GetLineOfBusiness();

            //var myJrl = GetAllJournal(f_date, t_date, option, branch);

            SalesOrderModel AccVchlList = new SalesOrderModel()
            {
                myCompany = myCom,
                areaZoneRef = myArea,
                Product = myPrd,
                myLineOfBusiness = myLOB

            };

            return View("RepInventoryFilter", AccVchlList);
        }


        public JsonResult FindInvTypeForReport(string prdName)
        {
            string? productType = null;

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     InvType
                                FROM         dbo.TBLSTCPRODUCTS
                                WHERE     (ProductName = @prdName)";


                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@prdName", SqlDbType.VarChar).Value = prdName.Trim();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read() && !rdr.IsDBNull(0))
                        {
                            productType = rdr["InvType"].ToString();
                        }
                    }
                }
            }

            return Json(new
            {
                invType = productType
            });
        }


        //***************************************************//
        //******* 13 A- Inventory Report Page ********//
        //***************************************************//


        [HttpGet("Sales/RepInventory")]
        public IActionResult RepInventory(string ProductName, string ProductType, DateTime t_date)
        {

            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myCom = GetComapnyInfo();

            // This would normally come from DB
            var data = GetInventoryReport(ProductName, ProductType, username, t_date);

            var branchList = data
                .Select(x => x.Branch)
                .Distinct()
                .ToList();

            var pivotInventory = data
                .GroupBy(x => new { x.ItemCode, x.ItemName, x.ChGroup })
                .Select(g =>
                {
                    var model = new InventoryPivotViewModel
                    {
                        ItemCode = g.Key.ItemCode,
                        ItemName = g.Key.ItemName,
                        ChGroup = g.Key.ChGroup
                    };

                    foreach (var branch in branchList)
                    {
                        model.BranchQty[branch] = g
                            .Where(x => x.Branch == branch)
                            .Sum(x => x.Qty);
                    }

                    return model;
                })
                .ToList();

            var columnTotals = new Dictionary<string, decimal>();

            foreach (var branch in branchList)
            {
                columnTotals[branch] = pivotInventory
                    .Sum(x => x.BranchQty.ContainsKey(branch)
                        ? x.BranchQty[branch]
                        : 0);
            }

            var viewModel = new InventoryReportViewModel
            {
                myCompany = myCom,
                BranchList = branchList,
                PivotInventory = pivotInventory,
                ColumnTotals = columnTotals
            };

            return View(viewModel);
        }



        [HttpGet("Sales/RepInventoryXXX")]
        public IActionResult RepInventoryXXX(string ProductName, string ProductType, DateTime t_date)
        {

            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myCom = GetComapnyInfo();

            var myVch = GetInventoryReport(ProductName, ProductType, username, t_date);


            SalesOrderModel VchDetails = new SalesOrderModel()
            {
                myCompany = myCom,
                //myCustomerLedger = myCustLed,

                myInventoryReport = myVch


            };


            return View("RepInventory", VchDetails);
        }

        public List<InventoryReport> GetInventoryReport(string ProductName, string ProductType, string UserName, DateTime ClDate)
        {
            List<InventoryReport> ListOfData = new List<InventoryReport>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SP_INV_REPORT_Qty", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@ProductType", SqlDbType.VarChar, 50).Value = ProductType;
                    cmd.Parameters.Add("@ProductName", SqlDbType.VarChar, 50).Value = ProductName;
                    cmd.Parameters.Add("@UserName", SqlDbType.VarChar, 50).Value = UserName;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = ClDate;

                    con.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            InventoryReport myData = new InventoryReport
                            {
                                ItemCode = rdr["ItemCode"]?.ToString() ?? string.Empty,
                                ItemName = rdr["ItemName"]?.ToString() ?? string.Empty,
                                ChGroup = rdr["ChGroup"]?.ToString() ?? string.Empty,
                                Qty = rdr["Qty"] != DBNull.Value ? Convert.ToDecimal(rdr["Qty"]) : 0,
                                Branch = rdr["BrName"]?.ToString() ?? string.Empty
                            };

                            ListOfData.Add(myData);
                        }
                    }
                }


                return ListOfData;
            }


        }

     

      

        //***************************************************//
        //******* 14- Tour Confirmation ********//
        //***************************************************//




       [HttpGet("Sales/TourConfirmation")]
        public IActionResult TourConfirmation()
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myTour = GetTourConfirmationList( username);

            TourStages myList = new TourStages()
            {
                myTourStagesList = myTour


            };

            //ViewData["Msg"] = string.Format(AccVchlList.myRefFieldColl);

            return View("TourConfirmation", myList);


        }


        public List<TourStages> GetTourConfirmationList( string UserName)
        {
            List<TourStages> ListOfVoucher = new List<TourStages>();


            var userLevel = FindUserLevel(UserName);

            if (UserName == "Admin")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE      (IssTo = N'Level-02') AND (Answar = N'Pending')", con);

                    con.Open();

             
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                       
                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }

            if (userLevel == "Level-02")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE    (IssTo = N'Level-02') AND (Answar = N'Pending')", con);

                    con.Open();

                  
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }



            return ListOfVoucher;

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





        [HttpPost("Sales/TourConfirmation")]
        public IActionResult TourConfirmation(string Ref, float amount, string remarks,
                                                string PreviousOriginator, string IssTo, string appType, string Originator)
        {

            if (!string.IsNullOrEmpty(Ref))
            {

                //  -FindIssueNumber()

                var myIss = FindTourIssueNumber(Ref);
                
                //TempData["Msg"]  = myIss.ToString();


                // Update Staus from Active to Null -UpdateApprovalStatus2Null()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"UPDATE TBLTOURVHSTAGE 
                                 SET Status = @Status
                                 WHERE Ref = @RefId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Setting Status = NULL
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = DBNull.Value;

                        cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = Ref;

                        int rowsAffected = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }

                // Update Staus from Answer to Null -UpdateAnswarStatus2Approval()
                
                
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string sql = @"UPDATE TBLTOURVHSTAGE
                                SET Answar = @Answar 
                                WHERE Ref = @Ref AND IssNo = @IssNo";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Approved";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                        }
                            
                        cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = Ref;
                        cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss;

                        int rows = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }
                


                // Insert Order Stage table new Information- SaveData2ApprovalStages_Approved()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"INSERT INTO TBLTOURVHSTAGE
                                (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                                VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Ref
                        cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = Ref;

                     
                        cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = Originator;
                       

                        // FullName is NULL
                        cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;

                        // IssNo
                        cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = myIss + 1;

                        // IssTo
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = IssTo;
                        }
                        else
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = PreviousOriginator;
                        }


                        // Amount
                        cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = amount;

                        // Answar = Rejected
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Pending";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                            UpdateTourStatusToRejected(Ref);
                        }


                        // Notes
                        if (string.IsNullOrWhiteSpace(remarks))
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = DBNull.Value;
                        else
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = remarks;

                        // Status
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                        int rows = cmd.ExecuteNonQuery();

                    }

                    conn.Close();
                }

                //ViewData["Msg"] = string.Format("DO is approved successfully!");



            }


                

            // ✅ Redirect after successful save
            return RedirectToAction("TourConfirmation", "Sales");


           

        }


        public void UpdateTourStatusToRejected(string reference)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "UPDATE comTourExpensesDetails SET Status = @Status WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Set Status = NULL
                    cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Rejected";

                    // Use parameterized query for safety
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    cmd.ExecuteNonQuery();
                }
            }
        }



        //***************************************************//
        //******* 15- Tour Authorization ********//
        //***************************************************//




        [HttpGet("Sales/TourAuthorization")]
        public IActionResult TourAuthorization()
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myTour = GetTourAuthorizationList( username);

            TourStages myList = new TourStages()
            {
                myTourStagesList = myTour


            };

            //ViewData["Msg"] = string.Format(AccVchlList.myRefFieldColl);

            return View("TourAuthorization", myList);

           
        }


        public List<TourStages> GetTourAuthorizationList( string UserName)
        {
            List<TourStages> ListOfVoucher = new List<TourStages>();


            var userLevel = FindUserLevel(UserName);

            if (UserName == "Admin")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE    (IssTo = N'Level-03') AND (Answar = N'Pending')", con);

                    con.Open();

               
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }
            if (userLevel == "Level-03")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE    (IssTo = N'Level-03') AND (Answar = N'Pending')", con);

                    con.Open();

                  
                    cmd.Parameters.AddWithValue("@UserName", UserName);


                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }



            return ListOfVoucher;

        }



        [HttpPost("Sales/TourAuthorization")]
        public IActionResult TourAuthorization(string Ref, float amount, string remarks,
                                             string PreviousOriginator, string IssTo, string appType, string Originator)
        {

            if (!string.IsNullOrEmpty(Ref))
            {

                //  -FindIssueNumber()

                var myIss = FindTourIssueNumber(Ref);

                //TempData["Msg"]  = myIss.ToString();


                // Update Staus from Active to Null -UpdateApprovalStatus2Null()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"UPDATE TBLTOURVHSTAGE 
                                 SET Status = @Status
                                 WHERE Ref = @RefId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Setting Status = NULL
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = DBNull.Value;

                        cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = Ref;

                        int rowsAffected = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }

                // Update Staus from Answer to Null -UpdateAnswarStatus2Approval()


                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string sql = @"UPDATE TBLTOURVHSTAGE
                                SET Answar = @Answar 
                                WHERE Ref = @Ref AND IssNo = @IssNo";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Approved";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                        }

                        cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = Ref;
                        cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss;

                        int rows = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }



                // Insert Order Stage table new Information- SaveData2ApprovalStages_Approved()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"INSERT INTO TBLTOURVHSTAGE
                                (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                                VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Ref
                        cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = Ref;


                        cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = Originator;


                        // FullName is NULL
                        cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;

                        // IssNo
                        cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = myIss + 1;

                        // IssTo
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = IssTo;
                        }
                        else
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = PreviousOriginator;
                        }


                        // Amount
                        cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = amount;

                        // Answar = Rejected
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Pending";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                            UpdateTourStatusToRejected(Ref);
                        }


                        // Notes
                        if (string.IsNullOrWhiteSpace(remarks))
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = DBNull.Value;
                        else
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = remarks;

                        // Status
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                        int rows = cmd.ExecuteNonQuery();

                    }

                    conn.Close();
                }

                //ViewData["Msg"] = string.Format("DO is approved successfully!");



            }




            // ✅ Redirect after successful save
            return RedirectToAction("TourAuthorization", "Sales");




        }






        //***************************************************//
        //******* 16- Tour Approval ********//
        //***************************************************//




        [HttpGet("Sales/TourApproval")]
        public IActionResult TourApproval()
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;


            var myTour = GetTourApprovalList(username);

            TourStages myList = new TourStages()
            {
                myTourStagesList = myTour


            };

            //ViewData["Msg"] = string.Format(AccVchlList.myRefFieldColl);

            return View("TourApproval", myList);

        }


        public List<TourStages> GetTourApprovalList( string UserName)
        {
            List<TourStages> ListOfVoucher = new List<TourStages>();


            var userLevel = FindUserLevel(UserName);

            if (UserName == "Admin")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE      (IssTo = N'Level-04') AND (Answar = N'Pending')", con);

                    con.Open();

                  
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }
            if (userLevel == "Level-04")
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, TourPerson, Originator, IssNo, IssTo, Status, Amount, Answar, Notes
                                                    FROM         dbo.Query_Tour_Expenses_Review
                                                    WHERE      (IssTo = N'Level-04') AND (Answar = N'Pending')", con);

                    con.Open();

               
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    cmd.CommandType = CommandType.Text;
                    SqlDataReader rdr = cmd.ExecuteReader();

                    while (rdr.Read())
                    {

                        TourStages myDetails = new TourStages();

                        //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);

                        myDetails.Ref = rdr["Ref"].ToString();
                        myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                        myDetails.Originator = rdr["Originator"].ToString();
                        myDetails.Amount = Convert.ToInt64(rdr["Amount"]);
                        myDetails.Answar = rdr["Answar"].ToString();
                        myDetails.Notes = rdr["Notes"].ToString();

                        ListOfVoucher.Add(myDetails);
                    }
                    con.Close();

                }

            }



            return ListOfVoucher;

        }


        [HttpPost("Sales/TourApproval")]
        public IActionResult TourApproval(string Ref, float amount, string remarks,
                                             string PreviousOriginator, string IssTo, string appType, string Originator)
        {

            if (!string.IsNullOrEmpty(Ref))
            {

                //  -FindIssueNumber()

                var myIss = FindTourIssueNumber(Ref);

                //TempData["Msg"]  = myIss.ToString();


                // Update Staus from Active to Null -UpdateApprovalStatus2Null()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"UPDATE TBLTOURVHSTAGE 
                                 SET Status = @Status
                                 WHERE Ref = @RefId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Setting Status = NULL
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = DBNull.Value;

                        cmd.Parameters.Add("@RefId", SqlDbType.VarChar).Value = Ref;

                        int rowsAffected = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }

                // Update Staus from Answer to Null -UpdateAnswarStatus2Approval()


                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string sql = @"UPDATE TBLTOURVHSTAGE
                                SET Answar = @Answar 
                                WHERE Ref = @Ref AND IssNo = @IssNo";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Approved";
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                        }

                        cmd.Parameters.Add("@Ref", SqlDbType.NVarChar).Value = Ref;
                        cmd.Parameters.Add("@IssNo", SqlDbType.NVarChar).Value = myIss;

                        int rows = cmd.ExecuteNonQuery();


                    }

                    conn.Close();
                }



                // Insert Order Stage table new Information- SaveData2ApprovalStages_Approved()

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();

                    string query = @"INSERT INTO TBLTOURVHSTAGE
                                (Ref, Originator, FullName, IssNo, IssTo, Amount, Answar, Notes, Status)
                                VALUES (@Ref, @Originator, @FullName, @IssNo, @IssTo, @Amount, @Answar, @Notes, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Ref
                        cmd.Parameters.Add("@Ref", SqlDbType.NChar).Value = Ref;


                        cmd.Parameters.Add("@Originator", SqlDbType.NChar).Value = Originator;


                        // FullName is NULL
                        cmd.Parameters.Add("@FullName", SqlDbType.NChar).Value = DBNull.Value;

                        // IssNo
                        cmd.Parameters.Add("@IssNo", SqlDbType.Int).Value = myIss + 1;

                        // IssTo
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = IssTo;
                        }
                        else
                        {
                            cmd.Parameters.Add("@IssTo", SqlDbType.NChar).Value = PreviousOriginator;
                        }


                        // Amount
                        cmd.Parameters.Add("@Amount", SqlDbType.Float).Value = amount;

                        // Answar = Rejected
                        if (appType == "Approve")
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Approved";
                            UpdateTourAccountsStatusOK(Ref);
                        }
                        else
                        {
                            cmd.Parameters.Add("@Answar", SqlDbType.NChar).Value = "Rejected";
                            UpdateTourStatusToRejected(Ref);
                        }


                        // Notes
                        if (string.IsNullOrWhiteSpace(remarks))
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = DBNull.Value;
                        else
                            cmd.Parameters.Add("@Notes", SqlDbType.NChar).Value = remarks;

                        // Status
                        cmd.Parameters.Add("@Status", SqlDbType.NChar).Value = "Active";

                        int rows = cmd.ExecuteNonQuery();

                    }

                    conn.Close();
                }

                //ViewData["Msg"] = string.Format("DO is approved successfully!");



            }




            // ✅ Redirect after successful save
            return RedirectToAction("TourApproval", "Sales");




        }



        public void UpdateTourAccountsStatusOK(string reference)
        {
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "UPDATE comTourExpensesDetails SET AccStatus = @AccStatus WHERE Ref = @Ref";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Set Status = NULL
                    cmd.Parameters.Add("@AccStatus", SqlDbType.NChar).Value = "OK";

                    // Use parameterized query for safety
                    cmd.Parameters.AddWithValue("@Ref", reference);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        //***************************************************//
        //******* 17- Tour Status ********//
        //***************************************************//




        [HttpGet("Sales/TourStatus")]
        public IActionResult TourStatus(DateTime myOpDate, DateTime myClDate, string Status)
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            if (Status == null) 
            { 
                Status = "Pending"; 
            }
         


            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }


            var myTour = GetTourStatusList(myOpDate, myClDate, username, Status);


            TourExpense myList = new TourExpense()
            {
               myTourExplList = myTour,
             

            };

            return View("TourStatus", myList);

        }


     
        public List<TourExpense> GetTourStatusList(DateTime OpDate, DateTime ClDate, string UserName, string Status)
        {
            List<TourExpense> ListOfVoucher = new List<TourExpense>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();
    
                string query = null;

                if (UserName == "Admin" && Status == "Pending")
                {
               
                    query = @"SELECT     TOP (100) PERCENT L.IssNo, L.Ref, CASE WHEN CHARINDEX('-', L.Ref) > 0 THEN LEFT(L.Ref, CHARINDEX('-', L.Ref) - 1) ELSE L.Ref END AS UserName, L.Amount, L.Stages, L.Status, L.Answer, 
                                                  L.Remarks, L.CreatedAt
                            FROM         dbo.comTourExpensesLog AS L INNER JOIN
                                                      (SELECT     Ref, MAX(IssNo) AS MaxIssNo
                                                        FROM          dbo.comTourExpensesLog
                                                        GROUP BY Ref) AS MaxLog ON L.Ref = MaxLog.Ref AND L.IssNo = MaxLog.MaxIssNo
                            WHERE     (L.Status = 'Pending')
                            GROUP BY L.IssNo, L.Ref, L.Amount, L.Stages, L.Status, L.Answer, L.Remarks, L.CreatedAt
                            ORDER BY CONVERT(VARCHAR(10), L.CreatedAt, 112), L.Ref, L.IssNo";
                }
                
                if(UserName == "Admin" && Status != "Pending")
                {
         
                    query = @"SELECT     TOP (100) PERCENT L.IssNo, L.Ref, CASE WHEN CHARINDEX('-', L.Ref) > 0 THEN LEFT(L.Ref, CHARINDEX('-', L.Ref) - 1) ELSE L.Ref END AS UserName, L.Amount, L.Stages, L.Status, L.Answer, 
                                                  L.Remarks, L.CreatedAt
                            FROM         dbo.comTourExpensesLog AS L INNER JOIN
                                                      (SELECT     Ref, MAX(IssNo) AS MaxIssNo
                                                        FROM          dbo.comTourExpensesLog
                                                        GROUP BY Ref) AS MaxLog ON L.Ref = MaxLog.Ref AND L.IssNo = MaxLog.MaxIssNo
                            WHERE     (L.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (L.CreatedAt < DATEADD(DAY, 1, CONVERT(DATETIME, @ClDate, 102)))
                            GROUP BY L.IssNo, L.Ref, L.Amount, L.Stages, L.Status, L.Answer, L.Remarks, L.CreatedAt
                            ORDER BY CONVERT(VARCHAR(10), L.CreatedAt, 112), L.Ref, L.IssNo";
                }

                if (UserName != "Admin" && Status == "Pending")
                {
          
                    query = @"SELECT     TOP (100) PERCENT L.IssNo, L.Ref, CASE WHEN CHARINDEX('-', L.Ref) > 0 THEN LEFT(L.Ref, CHARINDEX('-', L.Ref) - 1) ELSE L.Ref END AS UserName, L.Amount, L.Stages, L.Status, L.Answer, 
                                                  L.Remarks, L.CreatedAt
                            FROM         dbo.comTourExpensesLog AS L INNER JOIN
                                                      (SELECT     Ref, MAX(IssNo) AS MaxIssNo
                                                        FROM          dbo.comTourExpensesLog
                                                        GROUP BY Ref) AS MaxLog ON L.Ref = MaxLog.Ref AND L.IssNo = MaxLog.MaxIssNo
                            WHERE     (L.Ref LIKE @UserName + '-%') AND (L.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (L.CreatedAt < DATEADD(DAY, 1, CONVERT(DATETIME, @ClDate, 102))) OR
                                                  (L.Ref = @UserName) AND (@UserName NOT LIKE '%-%') AND (L.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (L.CreatedAt < DATEADD(DAY, 1, CONVERT(DATETIME, @ClDate, 102)))
                            GROUP BY L.IssNo, L.Ref, L.Amount, L.Stages, L.Status, L.Answer, L.Remarks, L.CreatedAt
                            ORDER BY CONVERT(VARCHAR(10), L.CreatedAt, 112), L.Ref, L.IssNo";
                }

                if (UserName != "Admin" && Status != "Pending")
                {

                    query = @"SELECT     TOP (100) PERCENT L.IssNo, L.Ref, CASE WHEN CHARINDEX('-', L.Ref) > 0 THEN LEFT(L.Ref, CHARINDEX('-', L.Ref) - 1) ELSE L.Ref END AS UserName, L.Amount, L.Stages, L.Status, L.Answer, 
                            L.Remarks, L.CreatedAt
                            FROM         dbo.comTourExpensesLog AS L INNER JOIN
                                                      (SELECT     Ref, MAX(IssNo) AS MaxIssNo
                                                        FROM          dbo.comTourExpensesLog
                                                        GROUP BY Ref) AS MaxLog ON L.Ref = MaxLog.Ref AND L.IssNo = MaxLog.MaxIssNo
                            WHERE     (L.Ref LIKE @UserName + '-%') AND (L.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (L.CreatedAt < DATEADD(DAY, 1, CONVERT(DATETIME, @ClDate, 102))) OR
                                                  (L.Ref = @UserName) AND (@UserName NOT LIKE '%-%') AND (L.CreatedAt >= CONVERT(DATETIME, @OpDate, 102)) AND (L.CreatedAt < DATEADD(DAY, 1, CONVERT(DATETIME, @ClDate, 102)))
                            GROUP BY L.IssNo, L.Ref, L.Amount, L.Stages, L.Status, L.Answer, L.Remarks, L.CreatedAt
                            ORDER BY CONVERT(VARCHAR(10), L.CreatedAt, 112), L.Ref, L.IssNo";
                }

                // Create and execute the SqlCommand
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@OpDate", OpDate);
                    cmd.Parameters.AddWithValue("@ClDate", ClDate);
                    cmd.Parameters.AddWithValue("@UserName", UserName);
                    cmd.CommandType = CommandType.Text;

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            TourExpense myDetails = new TourExpense
                            {
                                Ref = rdr["Ref"].ToString(),
                                TDate = Convert.ToDateTime(rdr["CreatedAt"]),
                                UserName = rdr["UserName"].ToString(),
                                Stages = rdr["Stages"].ToString(),
                                Amount = Convert.ToInt64(rdr["Amount"]),
                                Answer = rdr["Answer"].ToString(),
                                Status = rdr["Status"].ToString()
                            };

                            ListOfVoucher.Add(myDetails);
                        }
                    }
                }
            }

            return ListOfVoucher;
        }



        [HttpGet("Sales/RepTourStatus")]
        public IActionResult RepTourStatus(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetTourStagesDetails(Ref);



            TourExpensesLog VchDetails = new TourExpensesLog()
            {
                myCompany = myCom,
                myTourStagesList = myVch,



            };


            return View("RepTourStatus", VchDetails);
        }



        public List<TourExpensesLog> GetTourStagesDetails(string Ref)
        {


            List<TourExpensesLog> ListOfData = new List<TourExpensesLog>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"
                                SELECT     TOP (100) PERCENT dbo.comTourExpensesLog.Ref, dbo.comTourExpensesLog.IssNo, dbo.TBLCOM110070300.UserName, dbo.comTourExpensesLog.Amount, dbo.comTourExpensesLog.Stages, 
                                                      dbo.comTourExpensesLog.Status, dbo.comTourExpensesLog.Answer, dbo.comTourExpensesLog.Remarks, dbo.comTourExpensesLog.CreatedAt
                                FROM         dbo.comTourExpensesLog INNER JOIN
                                                      dbo.TBLCOM110070300 ON dbo.comTourExpensesLog.AppID = dbo.TBLCOM110070300.UserID
                                WHERE     (dbo.comTourExpensesLog.Ref = @Ref)
                                ORDER BY dbo.comTourExpensesLog.IssNo", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    TourExpensesLog MyData = new TourExpensesLog();


                    MyData.Ref = rdr["Ref"].ToString();
                    MyData.IssNo = Convert.ToInt32(rdr["IssNo"]);
                    MyData.UserName = rdr["UserName"].ToString();
                    MyData.Amount = Convert.ToInt64(rdr["Amount"]);
                    MyData.Stages = rdr["Stages"].ToString();
                    MyData.Status = rdr["Status"].ToString();
                    MyData.Answer = rdr["Answer"].ToString();
                    MyData.Remarks = rdr["Remarks"].ToString();
                    MyData.CreatedAt = Convert.ToDateTime(rdr["CreatedAt"]);

                    ListOfData.Add(MyData);

                }
                con.Close();

            }

            return ListOfData;

        }




        // ---------------------------------------------------------
        // SO Modal Form - Get Financial Summary
        // ---------------------------------------------------------


        public class FinancialItemModel
        {
            public string Particulars { get; set; }
            public string Amount { get; set; }
        }

        public class CustomerFinancialSummaryResponse
        {
            public double ControlAccBalance { get; set; }
            public double TotalOverallAmount { get; set; }
            public double CustomerLimit { get; set; }
            public List<FinancialItemModel> Items { get; set; } = new List<FinancialItemModel>();
        }

      
        [HttpGet]
        public JsonResult GetFinancialSummary(string controlAccText)
        {
            var response = new CustomerFinancialSummaryResponse();
            double myControlAccBalance = 0;
            double totalOverallAmount = 0;
            double customerLimit = 0;

            var processedRefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string connectionString = _configuration.GetConnectionString("MyConnectionSting");


            // 1. Fetch Customer Credit Limit (Select ONLY the numeric column)
            string custLimitQuery = @"SELECT CreditInAmt FROM dbo.TBLACC110050500 WHERE (AHead = @ControlAcc)";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand(custLimitQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ControlAcc", controlAccText ?? string.Empty);
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        double.TryParse(result.ToString(), out customerLimit);
                    }
                }
            }
            response.CustomerLimit = customerLimit;

            // 2. Control Account Balance Query
            string sqlStatement1 = "SELECT AHead, SUM(Amount) AS Amount " +
                                   "FROM dbo.TBLACC110050510 " +
                                   "WHERE (AHead = @ControlAcc) AND (Ref <> N'.Opening') " +
                                   "GROUP BY AHead";

            using (SqlConnection connection1 = new SqlConnection(connectionString))
            {
                using (SqlCommand sqlCmd1 = new SqlCommand(sqlStatement1, connection1))
                {
                    sqlCmd1.Parameters.AddWithValue("@ControlAcc", controlAccText ?? string.Empty);
                    connection1.Open();

                    using (SqlDataAdapter sqlDa1 = new SqlDataAdapter(sqlCmd1))
                    {
                        DataTable dt1 = new DataTable();
                        sqlDa1.Fill(dt1);

                        if (dt1.Rows.Count > 0 && dt1.Rows[0]["Amount"] != DBNull.Value)
                        {
                            double.TryParse(dt1.Rows[0]["Amount"].ToString(), out myControlAccBalance);
                        }
                    }
                }
            }

            totalOverallAmount += myControlAccBalance;
            response.ControlAccBalance = myControlAccBalance;

            response.Items.Add(new FinancialItemModel
            {
                Particulars = "Control Account Balance",
                Amount = myControlAccBalance.ToString("N2")
            });

            void ProcessQueryResults(string sqlStatement)
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(sqlStatement, conn))
                    {
                        cmd.Parameters.AddWithValue("@ControlAC", controlAccText ?? string.Empty);
                        conn.Open();

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                if (dt.Rows[i]["Amount"] != DBNull.Value)
                                {
                                    string refValue = dt.Rows[i]["Ref"].ToString();

                                    if (!processedRefs.Contains(refValue))
                                    {
                                        processedRefs.Add(refValue);

                                        double itemAmount = 0;
                                        double.TryParse(dt.Rows[i]["Amount"].ToString(), out itemAmount);

                                        totalOverallAmount += itemAmount;

                                        response.Items.Add(new FinancialItemModel
                                        {
                                            Particulars = refValue,
                                            Amount = itemAmount.ToString("N2")
                                        });
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // 3. Pending SO Balance Query (TBLSTC7000252144)
            string sqlStatement2 = @"SELECT b.ControlAC, t.Ref, SUM(t.Amount) AS Amount
                            FROM dbo.TBLSTC7000253755 AS t 
                            INNER JOIN dbo.TBLSTC7000207990 AS i ON t.ItemCode = i.ItemCode 
                            INNER JOIN dbo.TBLSTCPRODUCTS AS p ON i.ProductName = p.ProductName 
                            INNER JOIN dbo.TBLSTCBUYDETLS7 AS b ON t.CustID = b.CustID
                            WHERE (b.ControlAC = @ControlAC) AND (p.InvType = N'Common') AND (NOT EXISTS
                                (SELECT 1 AS Expr1
                                 FROM dbo.TBLSTC7000252144 AS s
                                 WHERE (ControlAcc = @ControlAC) AND (SORef = t.Ref)))
                            GROUP BY t.Ref, b.ControlAC";

            ProcessQueryResults(sqlStatement2);

            // 4. Pending SO Balance Query (TBLSTC700UNDTLS)
            string sqlStatement3 = @"SELECT b.ControlAC, t.Ref, SUM(t.Amount) AS Amount
                            FROM dbo.TBLSTC7000253755 AS t 
                            INNER JOIN dbo.TBLSTC7000207990 AS i ON t.ItemCode = i.ItemCode 
                            INNER JOIN dbo.TBLSTCPRODUCTS AS p ON i.ProductName = p.ProductName 
                            INNER JOIN dbo.TBLSTCBUYDETLS7 AS b ON t.CustID = b.CustID
                            WHERE (b.ControlAC = @ControlAC) AND (p.InvType = N'Unique') AND (NOT EXISTS
                                (SELECT 1 AS Expr1
                                 FROM dbo.TBLSTC700UNDTLS AS s
                                 WHERE (ControlAcc = @ControlAC) AND (SORef = t.Ref)))
                            GROUP BY t.Ref, b.ControlAC";

            ProcessQueryResults(sqlStatement3);

            response.TotalOverallAmount = totalOverallAmount;

            return Json(response); 
        
        }




































    }
}
