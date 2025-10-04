using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;
using System.Data;
using System.Reflection.PortableExecutable;
using System.Text;
using WebHAPSAcc01.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace WebHAPSAcc01.Controllers
{
    public class AccVoucherController : Controller
    {

        private readonly ILogger<AccVoucherController> _logger;
        private readonly IConfiguration _configuration;


        public AccVoucherController(ILogger<AccVoucherController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }


        //***************************************************//
        //******* 0- Common Functions, Methods etc   ********//
        //***************************************************//

        static string Incr(string text, int increment)
        {
            int i = Int32.Parse(new string(text.Reverse().TakeWhile(n => Char.IsNumber(n)).Reverse().ToArray()));
            string name = text.Substring(0, text.Length - i.ToString().Length);
            return name + (i + increment);
        }

        public List<AccMaster> GetAllAccHead()
        {
            List<AccMaster> ListOfAccHead = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT  AHead FROM dbo.AccMasters  WHERE (GStatus = N'AH') order by AHead", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyAccHead = new AccMaster();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccHead.AHead = rdr["AHead"].ToString();


                    ListOfAccHead.Add(MyAccHead);
                }
                con.Close();

            }

            return ListOfAccHead;
        }

        public List<AccMaster> GetAllBankAccounts()
        {
            List<AccMaster> ListOfBKAcc = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                FROM         dbo.AccMasters
                                                WHERE     (TypeID = 7) AND (GStatus = N'AH')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyBKHead = new AccMaster();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    MyBKHead.AHead = rdr["AHead"].ToString();


                    ListOfBKAcc.Add(MyBKHead);
                }
                con.Close();

            }

            return ListOfBKAcc;
        }

        public List<AccMaster> GetAllCashBankAccounts()
        {
            List<AccMaster> ListOfCahBKAcc = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (TypeID = 6 OR
                                                    TypeID = 7) AND (GStatus = N'AH')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyCashBKHead = new AccMaster();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    MyCashBKHead.AHead = rdr["AHead"].ToString();


                    ListOfCahBKAcc.Add(MyCashBKHead);
                }
                con.Close();

            }

            return ListOfCahBKAcc;
        }



        public List<BranchListVocher> GetAllBranch()
        {
            List<BranchListVocher> ListOfBranch = new List<BranchListVocher>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT  TOP (100) PERCENT BrID, BrName   FROM   dbo.Branches  ORDER BY BrName", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    BranchListVocher myBranch = new BranchListVocher();

                    myBranch.BrID = Convert.ToInt32(rdr["BrID"]);
                    myBranch.BrName = rdr["BrName"].ToString();


                    ListOfBranch.Add(myBranch);
                }
                con.Close();

            }

            return ListOfBranch;
        }


        public List<Company> GetComapnyInfo()
        {
            List<Company> ListOfComapny = new List<Company>();



            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT  ComName, Address1,Address2, OpDate, ClDate FROM dbo.Companies", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    Company myCompany = new Company();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myCompany.ComName = rdr["ComName"].ToString();
                    myCompany.Address1= rdr["Address1"].ToString();
                    myCompany.Address2 = rdr["Address2"].ToString();
                    myCompany.OpDate = Convert.ToDateTime(rdr["OpDate"]);
                    myCompany.ClDate = Convert.ToDateTime(rdr["ClDate"]);


                    ListOfComapny.Add(myCompany);
                }
                con.Close();

            }

            return ListOfComapny;

        }



        private int GetMaxVrSlId(string Ref)
        {
            int vrSlID = 0;


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand(@"SELECT     MAX(VrSL) AS VrSL
                                                            FROM         dbo.AccDetails
                                                            WHERE     (Ref = @Ref)", con))
                {
                    command.Parameters.AddWithValue("@Ref", Ref);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            vrSlID = reader.GetInt32(0);

                        }
                    }

                }

                con.Close();

            }

            return vrSlID;
        }

        private String GetOppositeHead01(string Ref)
        {
            string OppHead01 = null;

            int maxVrSL = GetMaxVrSlId(Ref);

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand(@"SELECT     AHead
                                                            FROM         dbo.AccDetails
                                                            WHERE     (Ref = @ref) AND (VrSL = @VrSL)", con))
                {
                    command.Parameters.AddWithValue("@Ref", Ref);
                    command.Parameters.AddWithValue("@VrSL", maxVrSL);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            OppHead01 = reader.GetString(0);

                        }
                    }

                }

                con.Close();

            }

            return OppHead01;
        }


        private String GetOppositeHead02(string Ref)
        {
            string OppHead02 = null;


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand(@"SELECT     AHead
                                                            FROM         dbo.AccDetails
                                                            WHERE     (Ref = @ref) AND (VrSL = 0)", con))
                {
                    command.Parameters.AddWithValue("@Ref", Ref);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            OppHead02 = reader.GetString(0);

                        }
                    }

                }

                con.Close();

            }

            return OppHead02;
        }


        //***************************************************//
        //******* 1- Bank Receipt Voucher Ref Create ********//
        //***************************************************//


        private string create_ref_receipt_voucher_br(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_BR = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "BR-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_BR = myRef + "000";
            }
            else
            {
                myRef_BR = myDBRef;
            }


            return Incr(myRef_BR, 1);

        }

        //***************************************************//
        //******* 2- Cash Receipt Voucher Ref Create ********//
        //***************************************************//


        private string create_ref_receipt_voucher_cr(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_CR = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "CR-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_CR = myRef + "000";
            }
            else
            {
                myRef_CR = myDBRef;
            }


            return Incr(myRef_CR, 1);

        }



        //**************************************//
        //******* 3- Receipt Voucher************//
        //**************************************//


        [HttpGet("AccVoucher/ReceiptVoucher")]
        public IActionResult ReceiptVoucher(string Ref)
        {

            DateTime myDate = DateTime.Now;

            var myHead = GetAllAccHead();
            var myBr = GetAllBranch();
            string myVch_Br = create_ref_receipt_voucher_br(myDate);
            string myVch_Cr = create_ref_receipt_voucher_cr(myDate);
            var myBk = GetAllBankAccounts();
            var myCashBk = GetAllCashBankAccounts();

            if (!string.IsNullOrEmpty(Ref))
            {
               var myVchDetails = GetVoucherDetails(Ref);

                //ViewData["Ck"] = Ref;

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_br = myVch_Br,
                    myReferance_cr = myVch_Cr,
                    myVoucherDetails =  myVchDetails,
                    myBankAccounts = myBk,
                    myCashBankAccounts = myCashBk,
                    

                };

                return View(AccModelList);

            }
            else
            {

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_br = myVch_Br,
                    myReferance_cr = myVch_Cr,
                    myBankAccounts = myBk,
                    myCashBankAccounts = myCashBk


                };
                return View(AccModelList);
            }

          
     
        }


        [HttpPost]
        public IActionResult StoreReceiptVoucher(string editRef, int br_id, String vType, DateTime trnDate, string[] accHead, 
                                                    int[] accDebit, int[] accCredit, String[] accRemarks, string[] accChNo, 
                                                    string[] accChDate, string[] accBank, string my_narration
                                                    )
        {
            

            //***** Checking Whether the Ref is null or Not *******

            if (!string.IsNullOrEmpty(editRef))
            {
                vType = editRef;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {
                if (vType.StartsWith("BR-"))
                {
                    string addRef_br = create_ref_receipt_voucher_br(trnDate);
                    vType = addRef_br;
                }
                else
                {
                    string addRef_cr = create_ref_receipt_voucher_cr(trnDate);
                    vType = addRef_cr;
                }
                    
                
            }

            //********* Store Entry in Database ***********
            
             using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
             {
                con.Open();


                for (int i = 0; i < accHead.Length; i++)
                {
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO AccDetails (BrID,VrType,VrSL,Ref,TDate, AHead, Amount, Narration, ChNo, ChDate, BName, Narration2) 
                                                            VALUES (@BrID,@VrType,@VrSL,@Ref, @Tdate, @AHead, @Amount, @Narration, @ChNo, @ChDate, @BName, @Narration2)", con))
                    {
                        cmd.Parameters.AddWithValue("@BrID", br_id);
                        if (vType.StartsWith("BR-"))
                        {
                         cmd.Parameters.AddWithValue("@VrType", "Bank Receipt");
                        }
                        else
                        {
                         cmd.Parameters.AddWithValue("@VrType", "Cash Receipt");
                        }
                        cmd.Parameters.AddWithValue("@VrSL", i);
                        cmd.Parameters.AddWithValue("@Ref", vType);
                        cmd.Parameters.AddWithValue("@TDate", trnDate);
                        cmd.Parameters.AddWithValue("@AHead", accHead[i]);
                        if (accDebit[i] > 0){
                            cmd.Parameters.AddWithValue("@Amount", accDebit[i]);
                        }
                        else{
                            cmd.Parameters.AddWithValue("@Amount", -accCredit[i]);
                        }
                        if (accRemarks[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration", accRemarks[i]);
                        }
                        if (accChNo[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChNo", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChNo", accChNo[i]);
                        }
                        if (accChDate[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChDate", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChDate", accChDate[i]);
                        }
                        if (accBank[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@BName", DBNull.Value);
                        }
                        else
                        {
                           cmd.Parameters.AddWithValue("@BName", accBank[i]);
                        }
                        if (my_narration == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration2", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration2", my_narration);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                //***** Update Opposite Head*******

                int myMaxVrSL = GetMaxVrSlId(vType);
                var myOppHead01 = GetOppositeHead01(vType);
                var myOppHead02 = GetOppositeHead02(vType);

                using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con1.Open();
                    string query1 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref";
                    SqlCommand cmd1 = new SqlCommand(query1, con1);

                    cmd1.Parameters.AddWithValue("@Ref", vType);
                    cmd1.Parameters.AddWithValue("@AHead", myOppHead01);
    
                    cmd1.ExecuteNonQuery();
                    con1.Close();

                }

                using (SqlConnection con2 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con2.Open();
                    string query2 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref AND VrSL = @VrSL";
                    SqlCommand cmd2 = new SqlCommand(query2, con2);

                    cmd2.Parameters.AddWithValue("@Ref", vType);
                    cmd2.Parameters.AddWithValue("@VrSL", myMaxVrSL);
                    cmd2.Parameters.AddWithValue("@AHead", myOppHead02);

                    cmd2.ExecuteNonQuery();
                    con2.Close();

                }

                //*********End Opposite Head Update***********************


                if (!string.IsNullOrEmpty(editRef))
                {
                    ViewData["Msg"] = string.Format("Entry upadated successfully!");
                }
                else
                {
                    ViewData["Msg"] = string.Format("Entry saved successfully!");
                }
                    

                con.Close();

             }

         
            DateTime myDate = DateTime.Now;
            var myHead = GetAllAccHead();
            var myBr = GetAllBranch();
            string myVch_Br = create_ref_receipt_voucher_br(myDate);
            string myVch_Cr = create_ref_receipt_voucher_cr(myDate);
            var myBk = GetAllBankAccounts();

            MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
            {
                myAccHeadList = myHead,
                myBranchList = myBr,
                myReferance_br = myVch_Br,
                myReferance_cr = myVch_Cr,
                myBankAccounts = myBk,

            };

            return View("ReceiptVoucher", AccModelList);



        }

      
        //**************************************//
        //******* 4- Receipt Voucher List ******//
        //**************************************//



        public List<AccDetails> GetReceiptVoucherList(DateTime OpDate, DateTime ClDate)
		{
			List<AccDetails> ListOfVoucher = new List<AccDetails>();



			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, MAX(AHead) AS AHead, SUM(Amount) AS Amount
                                                FROM         dbo.AccDetails
                                                WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (Amount > 0) AND (VrType = N'Bank Receipt' OR
                                                                        VrType = N'Cash Receipt')
                                                GROUP BY Ref, TDate", con);
			
                con.Open();

				cmd.Parameters.AddWithValue("@OpDate", OpDate);
				cmd.Parameters.AddWithValue("@ClDate", ClDate);


				cmd.CommandType = CommandType.Text;
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccDetails myDetails = new AccDetails();

					//MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
					myDetails.Ref = rdr["Ref"].ToString();
					myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
					myDetails.AHead = rdr["AHead"].ToString();
					myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

					ListOfVoucher.Add(myDetails);
				}
				con.Close();

			}

			return ListOfVoucher;

		}


		[HttpGet("AccVoucher/ReceiptVoucherList")]
		public IActionResult ReceiptVoucherList(DateTime myOpDate, DateTime myClDate)
        {

			//ViewData["Test"] = myOpDate;

			if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
            var myDt = GetReceiptVoucherList(myOpDate, myClDate);

            MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
            {
             myCompany = myCom,
             myAccDetails = myDt
             
            };

            return View("ReceiptVoucherList", AccVchlList);
        }


		[HttpPost("AccVoucher/ReceiptVoucherList")]
		public IActionResult DeleteReceiptVoucher(string Ref, DateTime myOpDate, DateTime myClDate)
		{

			if (!string.IsNullOrEmpty(Ref))
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from AccDetails  where Ref = @Ref";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@Ref", Ref);

					cmd.ExecuteNonQuery();
					con.Close();

				}

				ViewData["Msg"] = string.Format("Voucher deleted successfully!");
			}

			if (myOpDate.Date == DateTime.MinValue)
			{

				myOpDate = DateTime.Today;
			}

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
			var myDt = GetReceiptVoucherList(myOpDate, myClDate);

			MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
			{
				myCompany = myCom,
				myAccDetails = myDt

			};

			return View("ReceiptVoucherList", AccVchlList);
		}



        //***************************************************//
        //******* 5- Bank Payment Voucher Ref Create ********//
        //***************************************************//


        private string create_ref_payment_voucher_bp(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_BP = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "BP-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_BP = myRef + "000";
            }
            else
            {
                myRef_BP = myDBRef;
            }


            return Incr(myRef_BP, 1);

        }

        //***************************************************//
        //******* 6- Cash Payment Voucher Ref Create ********//
        //***************************************************//


        private string create_ref_payment_voucher_cp(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_CP = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "CP-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_CP = myRef + "000";
            }
            else
            {
                myRef_CP = myDBRef;
            }


            return Incr(myRef_CP, 1);

        }



        //**************************************//
        //******* 7- Payment Voucher************//
        //**************************************//


        [HttpGet("AccVoucher/PaymentVoucher")]
        public IActionResult PaymentVoucher(string Ref)
        {

            DateTime myDate = DateTime.Now;

            var myHead = GetAllAccHead();
            var myBr = GetAllBranch();
            string myVch_Bp = create_ref_payment_voucher_bp(myDate);
            string myVch_Cp = create_ref_payment_voucher_cp(myDate);
            var myBk = GetAllBankAccounts();
            var myCashBk = GetAllCashBankAccounts();

            if (!string.IsNullOrEmpty(Ref))
            {
                var myVchDetails = GetVoucherDetails(Ref);

                //ViewData["Ck"] = Ref;

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_bp = myVch_Bp,
                    myReferance_cp = myVch_Cp,
                    myVoucherDetails = myVchDetails,
                    myBankAccounts = myBk,
                    myCashBankAccounts = myCashBk,

                };

                return View(AccModelList);

            }
            else
            {

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_bp = myVch_Bp,
                    myReferance_cp = myVch_Cp,
                    myBankAccounts = myBk,
                    myCashBankAccounts = myCashBk,

                };
                return View(AccModelList);
            }



        }

        [HttpPost]
        public IActionResult StorePaymentVoucher(string editRef, int br_id, String vType, DateTime trnDate, string[] accHead,
                                                 int[] accDebit, int[] accCredit, String[] accRemarks, string[] accChNo,
                                                 string[] accChDate, string[] accBank, string my_narration
                                                 )
        {


            //***** Checking Whether the Ref is null or Not *******

            if (!string.IsNullOrEmpty(editRef))
            {
                vType = editRef;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {
                if (vType.StartsWith("BP-"))
                {
                    string addRef_bp = create_ref_payment_voucher_bp(trnDate);
                    vType = addRef_bp;
                }
                else
                {
                    string addRef_cp = create_ref_payment_voucher_cp(trnDate);
                    vType = addRef_cp;
                }


            }

            //********* Store Entry in Database ***********

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();


                for (int i = 0; i < accHead.Length; i++)
                {
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO AccDetails (BrID,VrType,VrSL,Ref,TDate, AHead, Amount, Narration, ChNo, ChDate, BName, Narration2) 
                                                            VALUES (@BrID,@VrType,@VrSL,@Ref, @Tdate, @AHead, @Amount, @Narration, @ChNo, @ChDate, @BName, @Narration2)", con))
                    {
                        cmd.Parameters.AddWithValue("@BrID", br_id);
                        if (vType.StartsWith("BP-"))
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Bank Payment");
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Cash Payment");
                        }
                        cmd.Parameters.AddWithValue("@VrSL", i);
                        cmd.Parameters.AddWithValue("@Ref", vType);
                        cmd.Parameters.AddWithValue("@TDate", trnDate);
                        cmd.Parameters.AddWithValue("@AHead", accHead[i]);
                        if (accDebit[i] > 0)
                        {
                            cmd.Parameters.AddWithValue("@Amount", accDebit[i]);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Amount", -accCredit[i]);
                        }
                        if (accRemarks[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration", accRemarks[i]);
                        }
                        if (accChNo[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChNo", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChNo", accChNo[i]);
                        }
                        if (accChDate[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChDate", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChDate", accChDate[i]);
                        }
                        if (accBank[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@BName", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@BName", accBank[i]);
                        }
                        if (my_narration == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration2", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration2", my_narration);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                //***** Update Opposite Head*******

                int myMaxVrSL = GetMaxVrSlId(vType);
                var myOppHead01 = GetOppositeHead01(vType);
                var myOppHead02 = GetOppositeHead02(vType);

                using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con1.Open();
                    string query1 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref";
                    SqlCommand cmd1 = new SqlCommand(query1, con1);

                    cmd1.Parameters.AddWithValue("@Ref", vType);
                    cmd1.Parameters.AddWithValue("@AHead", myOppHead01);

                    cmd1.ExecuteNonQuery();
                    con1.Close();

                }

                using (SqlConnection con2 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con2.Open();
                    string query2 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref AND VrSL = @VrSL";
                    SqlCommand cmd2 = new SqlCommand(query2, con2);

                    cmd2.Parameters.AddWithValue("@Ref", vType);
                    cmd2.Parameters.AddWithValue("@VrSL", myMaxVrSL);
                    cmd2.Parameters.AddWithValue("@AHead", myOppHead02);

                    cmd2.ExecuteNonQuery();
                    con2.Close();

                }

                //*********End Opposite Head Update***********************


                if (!string.IsNullOrEmpty(editRef))
                {
                    ViewData["Msg"] = string.Format("Entry upadated successfully!");
                }
                else
                {
                    ViewData["Msg"] = string.Format("Entry saved successfully!");
                }


                con.Close();

            }


            DateTime myDate = DateTime.Now;
            var myHead = GetAllAccHead();
            var myBp = GetAllBranch();
            string myVch_Bp = create_ref_payment_voucher_bp(myDate);
            string myVch_Cp = create_ref_payment_voucher_cp(myDate);
            var myBk = GetAllBankAccounts();

            MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
            {
                myAccHeadList = myHead,
                myBranchList = myBp,
                myReferance_br = myVch_Bp,
                myReferance_cr = myVch_Cp,
                myBankAccounts = myBk,

            };

            return View("PaymentVoucher", AccModelList);



        }

		//**************************************//
		//******* 8- Payment Voucher List ******//
		//**************************************//



		public List<AccDetails> GetPaymentVoucherList(DateTime OpDate, DateTime ClDate)
		{
			List<AccDetails> ListOfVoucher = new List<AccDetails>();



			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, MAX(AHead) AS AHead, SUM(Amount) AS Amount
                                                FROM         dbo.AccDetails
                                                WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (Amount > 0) AND (VrType = N'Bank Payment' OR
                                                                        VrType = N'Cash Payment')
                                                GROUP BY Ref, TDate", con);

				con.Open();

				cmd.Parameters.AddWithValue("@OpDate", OpDate);
				cmd.Parameters.AddWithValue("@ClDate", ClDate);


				cmd.CommandType = CommandType.Text;
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccDetails myDetails = new AccDetails();

					//MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
					myDetails.Ref = rdr["Ref"].ToString();
					myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
					myDetails.AHead = rdr["AHead"].ToString();
					myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

					ListOfVoucher.Add(myDetails);
				}
				con.Close();

			}

			return ListOfVoucher;

		}



		[HttpGet("AccVoucher/PaymentVoucherList")]
        public IActionResult PaymentVoucherList(DateTime myOpDate, DateTime myClDate)
        {

            //ViewData["Test"] = myOpDate;

            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }

            var myCom = GetComapnyInfo();
            var myDt = GetPaymentVoucherList(myOpDate, myClDate);

            MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
            {
                myCompany = myCom,
                myAccDetails = myDt

            };

            return View("PaymentVoucherList", AccVchlList);
        }


        [HttpPost("AccVoucher/PaymentVoucherList")]
        public IActionResult DeletePaymentVoucher(string Ref, DateTime myOpDate, DateTime myClDate)
        {

            if (!string.IsNullOrEmpty(Ref))
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "delete from AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", Ref);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                ViewData["Msg"] = string.Format("Voucher deleted successfully!");
            }

            if (myOpDate.Date == DateTime.MinValue)
            {

                myOpDate = DateTime.Today;
            }

            if (myClDate.Date == DateTime.MinValue)
            {
                myClDate = DateTime.Today;

            }

            var myCom = GetComapnyInfo();
            var myDt = GetPaymentVoucherList(myOpDate, myClDate);

            MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
            {
                myCompany = myCom,
                myAccDetails = myDt

            };

            return View("PaymentVoucherList", AccVchlList);
        }

		//***************************************************//
		//******* 9- Bank Transfer Voucher Ref Create ********//
		//***************************************************//


		private string create_ref_bank_transfer_voucher_bt(DateTime trnDate)
		{

			var myYear = "";
			var myMonth = "";
			var myRef = "";
			var myDBRef = "";
			var myRef_BT = "";


			if (trnDate != null)
			{
				//myYear = trnDate.Year.ToString().Substring(2);
				myYear = $"{trnDate:yy}";
				myMonth = $"{trnDate:MM}";
				myRef = "BT-" + myYear + "-" + myMonth + "-";
			}

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				con.Open();

				using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
				myRef_BT = myRef + "000";
			}
			else
			{
				myRef_BT = myDBRef;
			}


			return Incr(myRef_BT, 1);

		}

		//***************************************************//
		//******* 10- Bank Transfer Voucher Ref Create ********//
		//***************************************************//


		private string create_ref_cash_deposit_voucher_cd(DateTime trnDate)
		{

			var myYear = "";
			var myMonth = "";
			var myRef = "";
			var myDBRef = "";
			var myRef_CD = "";


			if (trnDate != null)
			{
				//myYear = trnDate.Year.ToString().Substring(2);
				myYear = $"{trnDate:yy}";
				myMonth = $"{trnDate:MM}";
				myRef = "CD-" + myYear + "-" + myMonth + "-";
			}

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				con.Open();

				using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
				myRef_CD = myRef + "000";
			}
			else
			{
				myRef_CD = myDBRef;
			}


			return Incr(myRef_CD, 1);

		}

		//***************************************************//
		//******* 11- Bank Transfer Voucher Ref Create ********//
		//***************************************************//


		private string create_ref_cash_withdrawn_voucher_cw(DateTime trnDate)
		{

			var myYear = "";
			var myMonth = "";
			var myRef = "";
			var myDBRef = "";
			var myRef_CW = "";


			if (trnDate != null)
			{
				//myYear = trnDate.Year.ToString().Substring(2);
				myYear = $"{trnDate:yy}";
				myMonth = $"{trnDate:MM}";
				myRef = "CW-" + myYear + "-" + myMonth + "-";
			}

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				con.Open();

				using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
				myRef_CW = myRef + "000";
			}
			else
			{
				myRef_CW = myDBRef;
			}


			return Incr(myRef_CW, 1);

		}


        //**************************************//
        //******* 12- Contra Voucher************//
        //**************************************//


        [HttpGet("AccVoucher/ContraVoucher")]
        public IActionResult ContraVoucher(string Ref)
        {

            DateTime myDate = DateTime.Now;

            var myHead = GetAllCashBankAccounts();
            var myBr = GetAllBranch();
            string myVch_Bt = create_ref_bank_transfer_voucher_bt(myDate);
            string myVch_Cd = create_ref_cash_deposit_voucher_cd(myDate);
            string myVch_Cw = create_ref_cash_withdrawn_voucher_cw(myDate);
            var myBk = GetAllBankAccounts();
           

            if (!string.IsNullOrEmpty(Ref))
            {
                var myVchDetails = GetVoucherDetails(Ref);

                //ViewData["Ck"] = Ref;

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_bt = myVch_Bt,
                    myReferance_cd = myVch_Cd,
                    myReferance_cw = myVch_Cw,
                    myVoucherDetails = myVchDetails,
                    myBankAccounts = myBk,
                   

                };

                return View(AccModelList);

            }
            else
            {

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_bt = myVch_Bt,
                    myReferance_cd = myVch_Cd,
                    myReferance_cw = myVch_Cw,
                    myBankAccounts = myBk,
                   

                };
                return View(AccModelList);
            }



        }

        [HttpPost]
        public IActionResult StoreContraVoucher(string editRef, int br_id, String vType, DateTime trnDate, string[] accHead,
                                                 int[] accDebit, int[] accCredit, String[] accRemarks, string[] accChNo,
                                                 string[] accChDate, string[] accBank, string my_narration
                                                 )
        {


            //***** Checking Whether the Ref is null or Not *******

            if (!string.IsNullOrEmpty(editRef))
            {
                vType = editRef;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {
                if (vType.StartsWith("BT-"))
                {
                    string addRef_bt = create_ref_bank_transfer_voucher_bt(trnDate);
                    vType = addRef_bt;
                }
                if (vType.StartsWith("CD-"))
                {
                    string addRef_cd = create_ref_cash_deposit_voucher_cd(trnDate);
                    vType = addRef_cd;
                }
                if (vType.StartsWith("CW-"))
                {
                    string addRef_cw = create_ref_cash_withdrawn_voucher_cw(trnDate);
                    vType = addRef_cw;
                }


            }

            //********* Store Entry in Database ***********

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();


                for (int i = 0; i < accHead.Length; i++)
                {
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO AccDetails (BrID,VrType,VrSL,Ref,TDate, AHead, Amount, Narration, ChNo, ChDate, BName, Narration2) 
                                                            VALUES (@BrID,@VrType,@VrSL,@Ref, @Tdate, @AHead, @Amount, @Narration, @ChNo, @ChDate, @BName, @Narration2)", con))
                    {
                        cmd.Parameters.AddWithValue("@BrID", br_id);
                        if (vType.StartsWith("BT-"))
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Bank Transfer");
                        }
                        if (vType.StartsWith("CD-"))
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Cash Deposit");
                        }
                        if (vType.StartsWith("CW-"))
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Cash Withdrawn");
                        }
                        cmd.Parameters.AddWithValue("@VrSL", i);
                        cmd.Parameters.AddWithValue("@Ref", vType);
                        cmd.Parameters.AddWithValue("@TDate", trnDate);
                        cmd.Parameters.AddWithValue("@AHead", accHead[i]);
                        if (accDebit[i] > 0)
                        {
                            cmd.Parameters.AddWithValue("@Amount", accDebit[i]);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Amount", -accCredit[i]);
                        }
                        if (accRemarks[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration", accRemarks[i]);
                        }
                        if (accChNo[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChNo", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChNo", accChNo[i]);
                        }
                        if (accChDate[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChDate", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChDate", accChDate[i]);
                        }
                        if (accBank[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@BName", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@BName", accBank[i]);
                        }
                        if (my_narration == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration2", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration2", my_narration);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                //***** Update Opposite Head*******

                int myMaxVrSL = GetMaxVrSlId(vType);
                var myOppHead01 = GetOppositeHead01(vType);
                var myOppHead02 = GetOppositeHead02(vType);

                using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con1.Open();
                    string query1 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref";
                    SqlCommand cmd1 = new SqlCommand(query1, con1);

                    cmd1.Parameters.AddWithValue("@Ref", vType);
                    cmd1.Parameters.AddWithValue("@AHead", myOppHead01);

                    cmd1.ExecuteNonQuery();
                    con1.Close();

                }

                using (SqlConnection con2 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con2.Open();
                    string query2 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref AND VrSL = @VrSL";
                    SqlCommand cmd2 = new SqlCommand(query2, con2);

                    cmd2.Parameters.AddWithValue("@Ref", vType);
                    cmd2.Parameters.AddWithValue("@VrSL", myMaxVrSL);
                    cmd2.Parameters.AddWithValue("@AHead", myOppHead02);

                    cmd2.ExecuteNonQuery();
                    con2.Close();

                }

                //*********End Opposite Head Update***********************


                if (!string.IsNullOrEmpty(editRef))
                {
                    ViewData["Msg"] = string.Format("Entry upadated successfully!");
                }
                else
                {
                    ViewData["Msg"] = string.Format("Entry saved successfully!");
                }


                con.Close();

            }


            DateTime myDate = DateTime.Now;
            var myHead = GetAllAccHead();
            var myBp = GetAllBranch();
            string myVch_Bp = create_ref_payment_voucher_bp(myDate);
            string myVch_Cp = create_ref_payment_voucher_cp(myDate);
            var myBk = GetAllBankAccounts();

            MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
            {
                myAccHeadList = myHead,
                myBranchList = myBp,
                myReferance_br = myVch_Bp,
                myReferance_cr = myVch_Cp,
                myBankAccounts = myBk,

            };

            return View("ContraVoucher", AccModelList);



        }


		//**************************************//
		//******* 13- Contra Voucher List ******//
		//**************************************//



		public List<AccDetails> GetContraVoucherList(DateTime OpDate, DateTime ClDate)
		{
			List<AccDetails> ListOfVoucher = new List<AccDetails>();



			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, MAX(AHead) AS AHead, SUM(Amount) AS Amount
                                                FROM         dbo.AccDetails
                                                WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (Amount > 0) AND (VrType = N'Bank Transfer' OR
                                                                        VrType = N'Cash Withdrawn' OR  VrType = N'Cash Deposit')
                                                GROUP BY Ref, TDate", con);

				con.Open();

				cmd.Parameters.AddWithValue("@OpDate", OpDate);
				cmd.Parameters.AddWithValue("@ClDate", ClDate);


				cmd.CommandType = CommandType.Text;
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccDetails myDetails = new AccDetails();

					//MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
					myDetails.Ref = rdr["Ref"].ToString();
					myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
					myDetails.AHead = rdr["AHead"].ToString();
					myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

					ListOfVoucher.Add(myDetails);
				}
				con.Close();

			}

			return ListOfVoucher;

		}



		[HttpGet("AccVoucher/ContraVoucherList")]
		public IActionResult ContraVoucherList(DateTime myOpDate, DateTime myClDate)
		{

			//ViewData["Test"] = myOpDate;

			if (myOpDate.Date == DateTime.MinValue)
			{

				myOpDate = DateTime.Today;
			}

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
			var myDt = GetContraVoucherList(myOpDate, myClDate);

			MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
			{
				myCompany = myCom,
				myAccDetails = myDt

			};

			return View("ContraVoucherList", AccVchlList);
		}


		[HttpPost("AccVoucher/ContraVoucherList")]
		public IActionResult DeleteContraVoucher(string Ref, DateTime myOpDate, DateTime myClDate)
		{

			if (!string.IsNullOrEmpty(Ref))
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from AccDetails  where Ref = @Ref";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@Ref", Ref);

					cmd.ExecuteNonQuery();
					con.Close();

				}

				ViewData["Msg"] = string.Format("Voucher deleted successfully!");
			}

			if (myOpDate.Date == DateTime.MinValue)
			{

				myOpDate = DateTime.Today;
			}

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
			var myDt = GetPaymentVoucherList(myOpDate, myClDate);

			MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
			{
				myCompany = myCom,
				myAccDetails = myDt

			};

			return View("ContraVoucherList", AccVchlList);
		}


        //***************************************************//
        //******* 14- Journal Voucher Ref Create *******//
        //***************************************************//


        private string create_ref_journal_voucher_jv(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_JV = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "JV-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM dbo.AccDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_JV = myRef + "000";
            }
            else
            {
                myRef_JV = myDBRef;
            }


            return Incr(myRef_JV, 1);

        }


        //**************************************//
        //******* 15- Journal Voucher************//
        //**************************************//



        [HttpGet("AccVoucher/JournalVoucher")]
        public IActionResult JournalVoucher(string Ref)
        {

            DateTime myDate = DateTime.Now;

            var myHead = GetAllAccHead();
            var myBr = GetAllBranch();
            string myVch_Jv = create_ref_journal_voucher_jv(myDate);
      
            var myBk = GetAllBankAccounts();


            if (!string.IsNullOrEmpty(Ref))
            {
                var myVchDetails = GetVoucherDetails(Ref);

                //ViewData["Ck"] = Ref;

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_jv = myVch_Jv,
                    myVoucherDetails = myVchDetails, // Extra for Edit Purpose
                    myBankAccounts = myBk,


                };

                return View(AccModelList);

            }
            else
            {

                MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
                {
                    myAccHeadList = myHead,
                    myBranchList = myBr,
                    myReferance_jv = myVch_Jv,
                    myBankAccounts = myBk,


                };
                return View(AccModelList);
            }



        }

        [HttpPost]
        public IActionResult StoreJournalVoucher(string editRef, int br_id, String vType, DateTime trnDate, string[] accHead,
                                                 int[] accDebit, int[] accCredit, String[] accRemarks, string[] accChNo,
                                                 string[] accChDate, string[] accBank, string my_narration
                                                 )
        {


            //***** Checking Whether the Ref is null or Not *******

            if (!string.IsNullOrEmpty(editRef))
            {
                vType = editRef;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {
                if (vType.StartsWith("JV-"))
                {
                    string addRef_jv = create_ref_journal_voucher_jv(trnDate);
                    vType = addRef_jv;
                }
             


            }

            //********* Store Entry in Database ***********

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();


                for (int i = 0; i < accHead.Length; i++)
                {
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO AccDetails (BrID,VrType,VrSL,Ref,TDate, AHead, Amount, Narration, ChNo, ChDate, BName, Narration2) 
                                                            VALUES (@BrID,@VrType,@VrSL,@Ref, @Tdate, @AHead, @Amount, @Narration, @ChNo, @ChDate, @BName, @Narration2)", con))
                    {
                        cmd.Parameters.AddWithValue("@BrID", br_id);
                        if (vType.StartsWith("JV-"))
                        {
                            cmd.Parameters.AddWithValue("@VrType", "Journal Voucher");
                        }
                      
                        cmd.Parameters.AddWithValue("@VrSL", i);
                        cmd.Parameters.AddWithValue("@Ref", vType);
                        cmd.Parameters.AddWithValue("@TDate", trnDate);
                        cmd.Parameters.AddWithValue("@AHead", accHead[i]);
                        if (accDebit[i] > 0)
                        {
                            cmd.Parameters.AddWithValue("@Amount", accDebit[i]);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Amount", -accCredit[i]);
                        }
                        if (accRemarks[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration", accRemarks[i]);
                        }
                        if (accChNo[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChNo", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChNo", accChNo[i]);
                        }
                        if (accChDate[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@ChDate", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ChDate", accChDate[i]);
                        }
                        if (accBank[i] == null)
                        {
                            cmd.Parameters.AddWithValue("@BName", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@BName", accBank[i]);
                        }
                        if (my_narration == null)
                        {
                            cmd.Parameters.AddWithValue("@Narration2", DBNull.Value);
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@Narration2", my_narration);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                //***** Update Opposite Head*******

                int myMaxVrSL = GetMaxVrSlId(vType);
                var myOppHead01 = GetOppositeHead01(vType);
                var myOppHead02 = GetOppositeHead02(vType);

                using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con1.Open();
                    string query1 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref";
                    SqlCommand cmd1 = new SqlCommand(query1, con1);

                    cmd1.Parameters.AddWithValue("@Ref", vType);
                    cmd1.Parameters.AddWithValue("@AHead", myOppHead01);

                    cmd1.ExecuteNonQuery();
                    con1.Close();

                }

                using (SqlConnection con2 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con2.Open();
                    string query2 = "Update dbo.AccDetails set OpositeHead=@AHead Where Ref = @ref AND VrSL = @VrSL";
                    SqlCommand cmd2 = new SqlCommand(query2, con2);

                    cmd2.Parameters.AddWithValue("@Ref", vType);
                    cmd2.Parameters.AddWithValue("@VrSL", myMaxVrSL);
                    cmd2.Parameters.AddWithValue("@AHead", myOppHead02);

                    cmd2.ExecuteNonQuery();
                    con2.Close();

                }

                //*********End Opposite Head Update***********************


                if (!string.IsNullOrEmpty(editRef))
                {
                    ViewData["Msg"] = string.Format("Entry upadated successfully!");
                }
                else
                {
                    ViewData["Msg"] = string.Format("Entry saved successfully!");
                }


                con.Close();

            }


            DateTime myDate = DateTime.Now;
            var myHead = GetAllAccHead();
            var myBp = GetAllBranch();
            string myVch_jv = create_ref_journal_voucher_jv(myDate);
            var myBk = GetAllBankAccounts();

            MultipleVocherViewModel AccModelList = new MultipleVocherViewModel()
            {
                myAccHeadList = myHead,
                myBranchList = myBp,
                myReferance_jv = myVch_jv,
                myBankAccounts = myBk,

            };

            return View("JournalVoucher", AccModelList);



        }


		//**************************************//
		//******* 16- Journal Voucher List ******//
		//**************************************//



		public List<AccDetails> GetJournalVoucherList(DateTime OpDate, DateTime ClDate)
		{
			List<AccDetails> ListOfVoucher = new List<AccDetails>();



			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Ref, TDate, MAX(AHead) AS AHead, SUM(Amount) AS Amount
                                                FROM         dbo.AccDetails
                                                WHERE     (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (Amount > 0) AND (VrType = N'Journal Voucher')
                                                GROUP BY Ref, TDate", con);

				con.Open();

				cmd.Parameters.AddWithValue("@OpDate", OpDate);
				cmd.Parameters.AddWithValue("@ClDate", ClDate);


				cmd.CommandType = CommandType.Text;
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccDetails myDetails = new AccDetails();

					//MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
					myDetails.Ref = rdr["Ref"].ToString();
					myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
					myDetails.AHead = rdr["AHead"].ToString();
					myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

					ListOfVoucher.Add(myDetails);
				}
				con.Close();

			}

			return ListOfVoucher;

		}



		[HttpGet("AccVoucher/JournalVoucherList")]
		public IActionResult JournalVoucherList(DateTime myOpDate, DateTime myClDate)
		{

			//ViewData["Test"] = myOpDate;

			if (myOpDate.Date == DateTime.MinValue)
			{

				myOpDate = DateTime.Today;
			}

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
			var myDt = GetJournalVoucherList(myOpDate, myClDate);

			MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
			{
				myCompany = myCom,
				myAccDetails = myDt

			};

			return View("JournalVoucherList", AccVchlList);
		}


		[HttpPost("AccVoucher/JournalVoucherList")]
		public IActionResult DeleteJournalVoucher(string Ref, DateTime myOpDate, DateTime myClDate)
		{

			if (!string.IsNullOrEmpty(Ref))
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from AccDetails  where Ref = @Ref";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@Ref", Ref);

					cmd.ExecuteNonQuery();
					con.Close();

				}

				ViewData["Msg"] = string.Format("Voucher deleted successfully!");
			}

			if (myOpDate.Date == DateTime.MinValue)
			{

				myOpDate = DateTime.Today;
			}

			if (myClDate.Date == DateTime.MinValue)
			{
				myClDate = DateTime.Today;

			}

			var myCom = GetComapnyInfo();
			var myDt = GetPaymentVoucherList(myOpDate, myClDate);

			MultipleVocherListViewModel AccVchlList = new MultipleVocherListViewModel()
			{
				myCompany = myCom,
				myAccDetails = myDt

			};

			return View("JournalVoucherList", AccVchlList);
		}



		//**************************************//
		//******* 17- Control Acc Voucher********//
		//**************************************//

		public IActionResult ControlAccVoucher()
		{
			return View();
		}




		//**************************************//
		//******* 30- Report Voucher************//
		//**************************************//

		public List<AccDetails> GetVoucherDetails(string Ref)
        {
            List<AccDetails> VoucherDetails = new List<AccDetails>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT BrID, VrType, VrSL, Ref, TDate, AHead, OpositeHead, Amount, ChNo, ChDate, BName, Narration, Narration2, BRMatch, BRMonth, SubID, SubHead
                                                  FROM  dbo.AccDetails
                                                  WHERE  (Ref = @Ref)", con);

                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);
           


                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccDetails myDetails = new AccDetails();

                    //MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    myDetails.VrType = rdr["VrType"].ToString();
                    myDetails.Ref = rdr["Ref"].ToString();
                    myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    myDetails.AHead = rdr["AHead"].ToString();
                    myDetails.Narration = rdr["Narration"].ToString();
                    myDetails.Narration2 = rdr["Narration2"].ToString();
                    myDetails.ChNo = rdr["ChNo"].ToString();
                    if (rdr["chDate"] != DBNull.Value)
                    {
                        myDetails.ChDate = Convert.ToDateTime(rdr["ChDate"]);
                    }
                        
                    myDetails.BName = rdr["BName"].ToString();
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

                    VoucherDetails.Add(myDetails);
                }
                con.Close();

            }

            return VoucherDetails;

        }

        public List<AccDetails> GetVoucherTotal(string? Ref)
        {
            List<AccDetails> VoucherTotal = new List<AccDetails>();

       
            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     SUM(Amount) AS Amount
                                                    FROM         dbo.AccDetails
                                                    WHERE     (Ref = @Ref) AND (Amount > 0)", con);

                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);



                cmd.CommandType = CommandType.Text;
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccDetails myDetails = new AccDetails();
                                  
                    myDetails.Amount = Convert.ToInt64(rdr["Amount"]);

                    VoucherTotal.Add(myDetails);
                }
                con.Close();

            }

            return VoucherTotal;

        }


       


        [HttpGet("AccVoucher/RepAccountVoucher")]
        public IActionResult RepAccountVoucher(string Ref)
		{
            var myCom = GetComapnyInfo();
            var myVch = GetVoucherDetails(Ref);
            var myTotal = GetVoucherTotal(Ref);
           

            MultipleVocherReportViewModel AccVchDetails = new MultipleVocherReportViewModel()
            {
                myCompany = myCom,
                myAccDetails = myVch,
                myTotalAmount = myTotal
      

            };


            return View("RepAccountVoucher", AccVchDetails);
		}


       














    }
}
