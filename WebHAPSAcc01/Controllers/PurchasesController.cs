using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Security.Cryptography;
using System;
using WebHAPSAcc01.Models;
using System.Data;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using System.Runtime.InteropServices.JavaScript;

namespace WebHAPSAcc01.Controllers
{
    public class PurchasesController : Controller
    {


        private readonly ILogger<PurchasesController> _logger;
        private readonly IConfiguration _configuration;


        public PurchasesController(ILogger<PurchasesController> logger, IConfiguration Configuration)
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
        //******* 1- Supplier/Paybale   ********//
        //***************************************************//

        public IActionResult Payable()
        {
            var myCntAcc = GetSupplierControlAcc();

            MultiplePurchasesViewModel SalesModelList = new MultiplePurchasesViewModel()
            {
               
                myControlAcc = myCntAcc,


            };

            return View(SalesModelList);
        }

        public List<AccMaster> GetSupplierControlAcc()
        {
            List<AccMaster> ListOfAcc = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT AHead
                                            FROM         dbo.AccMasters
                                            WHERE     (ControlAC = N'Supplier')
                                            ORDER BY AHead", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyAcc = new AccMaster();


                    MyAcc.AHead = rdr["AHead"].ToString();


                    ListOfAcc.Add(MyAcc);
                }
                con.Close();

            }

            return ListOfAcc;
        }

      

      
        [HttpPost]
        public IActionResult StoreSupplier(Supplier supplier, int Cust_Id)
        {
            if (Cust_Id == 0)
            {

                String myID = create_supplier_id(supplier.SupType);


                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();

                    string query = @"INSERT INTO  dbo.Suppliers
                    ( SupID, BusinessName, PropietorName, SonOF, SupBIN, NID, CreditLimit, CreditDays, SupAddress, SupContact, TradeLicense, SupEmail, 
                      VATReg, TIN, Passport, ControlAC, OpeningBal, Sign, SupType, Remarks) 
                    VALUES 
                    (@SupID, @BusinessName, @PropietorName, @SonOF, @SupBIN, @NID, @CreditLimit, @CreditDays, @SupAddress, @SupContact, 
                        @TradeLicense, @SupEmail, @VATReg, @TIN, @Passport, @ControlAC,  @OpeningBal, @Sign, @SupType, @Remarks)";

                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@SupID", myID);
                    cmd.Parameters.AddWithValue("@BusinessName", supplier.BusinessName);
                    cmd.Parameters.AddWithValue("@PropietorName", supplier.PropietorName);
                    cmd.Parameters.AddWithValue("@SonOF", supplier.SonOF ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@SupBIN", supplier.SupBIN ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@NID", supplier.NID ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CreditLimit", supplier.CreditLimit ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CreditDays", supplier.CreditDays ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@SupAddress", supplier.SupAddress ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@SupContact", supplier.SupContact ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@TradeLicense", supplier.TradeLicense ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@SupEmail", supplier.SupEmail ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@VATReg", supplier.VATReg ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@TIN", supplier.TIN ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Passport", supplier.Passport ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@ControlAC", supplier.ControlAC ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@OpeningBal", supplier.OpeningBal ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Sign", supplier.Sign ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@SupType", supplier.SupType ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Remarks", supplier.Remarks ?? (object)DBNull.Value);


                    cmd.ExecuteNonQuery();
                    con.Close();

                }





            }

            return RedirectToAction("myMsgSaveSupplier");

        }

        public IActionResult myMsgSaveSupplier()
        {
            var myCntAcc = GetSupplierControlAcc();

            MultiplePurchasesViewModel SalesModelList = new MultiplePurchasesViewModel()
            {

                myControlAcc = myCntAcc,


            };

            ViewData["Msg"] = string.Format("Supplier Saved successfully !!");

            return View("Payable", SalesModelList);
        }


        private string create_supplier_id(string SupType)
        {


            var mySupID = "";

            if (SupType == "Credit")
            {
                mySupID = "CRE-";
            }

            if (SupType == "Cash")
            {
                mySupID = "CSH-";
            }

         

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(SupID) AS SupID FROM  dbo.Suppliers  WHERE SupID LIKE '%' + @SupID + '%'", con))
                {
                    command.Parameters.AddWithValue("@SupID", mySupID);

                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            //accID = reader.GetInt32(0);
                            mySupID = reader.GetString(0);
                        }
                        else
                        {
                            mySupID = mySupID + "000";
                        }


                    }

                }

                con.Close();

            }



            return Incr(mySupID, 1);

        }

        //***************************************************//
        //******* 2- Supplier/Paybale List   ********//
        //***************************************************//


        public IActionResult PayableList()
        {
			var mySup = GetAllSupplier();

			MultiplePurchasesViewModel ModelListSup = new MultiplePurchasesViewModel()
			{

				mySupplier = mySup,


			};
			return View("PayableList", ModelListSup);
        }


		public List<Supplier> GetAllSupplier()
		{
			List<Supplier> ListOfData = new List<Supplier>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     SupID, BusinessName, SupAddress, SupContact, SupEmail
                                                FROM         dbo.Suppliers Order By SupID", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					Supplier MyDt = new Supplier();

					MyDt.SupID = rdr[0].ToString();
					MyDt.BusinessName = rdr[1].ToString();
					MyDt.SupAddress = rdr[2].ToString();
					MyDt.SupContact = rdr[3].ToString();
					MyDt.SupEmail = rdr[4].ToString();


					ListOfData.Add(MyDt);
				}
				con.Close();

			}

			return ListOfData;
		}

		[HttpPost("Purchases/PayableList")]
		public IActionResult DeletePayable(string SupID)
		{

			if (!string.IsNullOrEmpty(SupID))
			{
				// **** Checking any data lying under the group****
				DataTable dt = new DataTable();
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = @"SELECT      SupID
                                    FROM         dbo.InvtDetails
                                    WHERE     ( SupID = @SupID)";
					SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
					sqlDa.SelectCommand.Parameters.AddWithValue("@SupID", SupID);
					sqlDa.Fill(dt);

					if (dt.Rows.Count > 0)
					{
						ViewData["Msg"] = string.Format("DataFound");

					}
					else
					{
						using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
						{
							con1.Open();
							string query1 = "delete from dbo.Suppliers  where SupID = @SupID";
							SqlCommand cmd1 = new SqlCommand(query1, con1);

							cmd1.Parameters.AddWithValue("@SupID", SupID);

							cmd1.ExecuteNonQuery();
							con1.Close();

						}

						ViewData["Msg"] = string.Format("Supplier deleted successfully !! ");
					}

					con.Close();
				}




			}


			//This Next Step is for Reload the Data Again as same View is using for Delete & Listing

			var mySup = GetAllSupplier();

			MultiplePurchasesViewModel ModelListSup = new MultiplePurchasesViewModel()
			{

				mySupplier = mySup,


			};


			return View("PayableList", ModelListSup);

		}

		//***************************************************//
		//******* 3- Purchases Invoice   ********//
		//***************************************************//
		public IActionResult PurchasesInvoice(string Ref)
        {

            DateTime myDate = DateTime.Now;


            var myBr = GetAllBranch();
            var mySup = GetAllSupplier();
            var myVat = GetAllVATAcc();
            var myPur = GetAllPurchasesAcc();
            var myCreditAcc = GetAllCreditAcc();
            var myTds = GetAllTDSAcc();
            var myVds = GetAllVDSAcc();
            var myAit = GetAllAITAcc();
            var myAt = GetAllATAcc();
            var myItem = GetAllInvtItem();

            string myVch_PI = create_ref_purchases_invoice(myDate);

            if (!string.IsNullOrEmpty(Ref))
            {
                var myDtlbyID = GetPurchasesInvoiceForEdit(Ref);

                MultiplePurchasesViewModel ModelListSup = new MultiplePurchasesViewModel()
                {
                    myBranchList = myBr,
                    myReferance_PI = myVch_PI,
                    mySupplier = mySup,
                    myVATAcc = myVat,
                    myPurchasesAcc = myPur,
                    myCreditAcc = myCreditAcc,
                    myTDSAcc = myTds,
                    myVDSAcc = myVds,
                    myAITAcc = myAit,
                    myATAcc = myAt,
                    myInvtItemList = myItem,
                    myVoucherDetails = myDtlbyID,



                };

                return View(ModelListSup);
            }
            else
            {
                MultiplePurchasesViewModel ModelListSup = new MultiplePurchasesViewModel()
                {
                    myBranchList = myBr,
                    myReferance_PI = myVch_PI,
                    mySupplier = mySup,
                    myVATAcc = myVat,
                    myPurchasesAcc = myPur,
                    myCreditAcc = myCreditAcc,
                    myTDSAcc = myTds,
                    myVDSAcc = myVds,
                    myAITAcc = myAit,
                    myATAcc = myAt,
                    myInvtItemList = myItem,
                   



                };

                return View(ModelListSup);
            }

          

			
        }



        public List<InvtDetailForReport> GetPurchasesInvoiceForEdit(string Ref)
        {
            List<InvtDetailForReport> ListOfData = new List<InvtDetailForReport>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.InvtDetails.BrID, dbo.Branches.BrName, dbo.InvtDetails.VrType, dbo.InvtDetails.VrSL, dbo.InvtDetails.TDate, dbo.InvtDetails.Ref, dbo.InvtDetails.ItemCode, dbo.InvtMasters.ItemName, 
                                                dbo.InvtDetails.Unit, dbo.InvtDetails.Qty, dbo.InvtDetails.Rate, dbo.InvtDetails.Amount, dbo.InvtDetails.VAT, dbo.InvtDetails.TDS, dbo.InvtDetails.VDS, dbo.InvtDetails.AIT, dbo.InvtDetails.SD, 
                                                dbo.InvtDetails.Discount, dbo.InvtDetails.Narration, dbo.InvtDetails.ItemType, dbo.InvtDetails.TranType, dbo.InvtDetails.BatchRef, dbo.InvtDetails.BatchRefDate, dbo.InvtDetails.SupID, 
                                                dbo.InvtDetails.SupName, dbo.InvtDetails.SupContact, dbo.InvtDetails.SupAddress, dbo.InvtDetails.GrossDiscount, dbo.InvtDetails.Narration2, dbo.InvtDetails.TranSource, dbo.InvtDetails.PRORef, 
                                                dbo.InvtDetails.RTNRef, dbo.InvtDetails.PurType
                                                FROM         dbo.InvtDetails INNER JOIN
                                                dbo.InvtMasters ON dbo.InvtDetails.ItemCode = dbo.InvtMasters.ItemCode INNER JOIN
                                                dbo.Branches ON dbo.InvtDetails.BrID = dbo.Branches.BrID
                                                WHERE     (dbo.InvtDetails.Ref = @Ref)", con);

                cmd.CommandType = CommandType.Text;
                con.Open();
                cmd.Parameters.AddWithValue("@Ref", Ref);
                SqlDataReader rdr = cmd.ExecuteReader();

                if (rdr.HasRows)
                {
                    while (rdr.Read())
                    {

                        InvtDetailForReport MyData = new InvtDetailForReport();

                        //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                        MyData.VrType = rdr["VrType"].ToString();
                        MyData.Ref = rdr["Ref"].ToString();
                        MyData.TDate = Convert.ToDateTime(rdr["TDate"]);
                        MyData.BrName = rdr["BrName"].ToString();
                        MyData.SupID = rdr["SupID"].ToString();
                        MyData.SupName = rdr["SupName"].ToString();
                        MyData.SupContact = rdr["SupContact"].ToString();
                        MyData.SupAddress = rdr["SupAddress"].ToString();
                        MyData.ItemCode = rdr["ItemCode"].ToString();
                        MyData.ItemName = rdr["ItemName"].ToString();
                        MyData.Unit = rdr["Unit"].ToString();
                        MyData.Rate = Convert.ToInt64(rdr["Rate"]);
                        MyData.Qty = Convert.ToInt64(rdr["Qty"]);
                        MyData.Discount = Convert.ToInt64(rdr["Discount"]);
                        MyData.Amount = Convert.ToInt64(rdr["Amount"]);
                        MyData.VAT = Convert.ToInt64(rdr["VAT"]);
                        MyData.TDS = Convert.ToInt64(rdr["TDS"]);
                        MyData.VDS = Convert.ToInt64(rdr["VDS"]);
                        MyData.GrossDiscount = Convert.ToInt64(rdr["GrossDiscount"]);



                        ListOfData.Add(MyData);
                    }
                }

                con.Close();

            }

            return ListOfData;
        }



        [HttpPost]
        public IActionResult StorePurchasesInvoice(string editRef, int Br_Id, String vType, DateTime trnDate, string[] ItemName, string[] Uom, 
                                                  decimal[] Qty, decimal[] Rate, decimal[] Vat, decimal[] Tds, decimal[] Vds, string my_narration, string sup_Name,
                                                  string Sup_Contact, string Sup_Address, string mySType, 
                                                  string Currency, string Pur_Acc, string Credit_Acc, string Dis_Acc, string Vat_Acc, 
                                                  decimal t_amount_2, decimal t_vat_2, decimal t_dis_2, string ProductType, string purType,
                                                    string Tds_Acc, string Vds_Acc, string Ait_Acc, string At_Acc,
                                                   decimal t_tds_2, decimal t_vds_2, decimal t_total_2)
        {




            //***** Checking Whether the Ref is null or Not *******

            if (!string.IsNullOrEmpty(editRef))
            {
                vType = editRef;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from dbo.InvtDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Delete from dbo.AccDetails  where Ref = @Ref";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Ref", editRef);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
            }
            else
            {

                string addRef_PI = create_ref_purchases_invoice(trnDate);
                vType = addRef_PI;




            }

            //********* Store Sales Entry in Database ***********

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();


                for (int i = 0; i < ItemName.Length; i++)
                {
                    using (SqlCommand command = new SqlCommand(@"  INSERT INTO dbo.InvtDetails
                                                            (
                                                                BrID, VrType, VrSL, TDate, Ref, ItemCode, Unit, Qty, Rate, Amount, VAT, AIT, SD, Discount, Narration,
                                                                ItemType, TranType, BatchRef, BatchRefDate, SupID, SupName, SupContact, SupAddress, GrossDiscount, TDS, VDS, Narration2,
                                                                TranSource, PRORef, RTNRef, PurType
                                                            ) 
                                                            VALUES 
                                                            (
                                                                @BrID, @VrType, @VrSL, @TDate, @Ref, @ItemCode, @Unit, @Qty, @Rate, @Amount, @VAT, @AIT, @SD, @Discount, @Narration,
                                                                @ItemType, @TranType, @BatchRef, @BatchRefDate, @SupID, @SupName, @SupContact, @SupAddress, @GrossDiscount, @TDS, @VDS, @Narration2,
                                                                @TranSource, @PRORef, @RTNRef, @PurType
                                                            );", con))
                    {
                        // Adding parameters
                        command.Parameters.AddWithValue("@BrID", Br_Id);
                        command.Parameters.AddWithValue("@VrType", "Purchases Invoice");
                        command.Parameters.AddWithValue("@VrSL", i);
                        command.Parameters.AddWithValue("@TDate", trnDate);
                        command.Parameters.AddWithValue("@Ref", vType);

                        //**** Split ItemName Into 2 Parts by Special Character **** 
                        string[] parts = ItemName[i].Split(':');
                        if (parts.Length == 2)
                        {
                            string firstPart = parts[0].Trim();  // This will be "Part1"
                            //string secondPart = parts[1]; // This will be "Part2"

                            // Add each part to the command parameters
                            command.Parameters.AddWithValue("@ItemCode", firstPart);

                        }
                        //command.Parameters.AddWithValue("@ItemCode", "IC001");
                        command.Parameters.AddWithValue("@Unit", Uom[i]);
                        command.Parameters.AddWithValue("@Qty", Qty[i]);
                        command.Parameters.AddWithValue("@Rate", Rate[i]);
                        command.Parameters.AddWithValue("@Amount", Qty[i] * Rate[i]);
                        command.Parameters.AddWithValue("@VAT", Vat[i]);
						command.Parameters.AddWithValue("@TDS", Tds[i]);
						command.Parameters.AddWithValue("@VDS", Vds[i]);
						command.Parameters.AddWithValue("@AIT", 0);
                        command.Parameters.AddWithValue("@SD", 0);
                        command.Parameters.AddWithValue("@Discount", 0);
                        command.Parameters.AddWithValue("@Narration", my_narration ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@ItemType", ProductType);
                        command.Parameters.AddWithValue("@TranType", "Credit");
                        command.Parameters.AddWithValue("@BatchRef", DBNull.Value);
                        command.Parameters.AddWithValue("@BatchRefDate", DBNull.Value);

						//**** Split Customer Into 2 Parts by Special Character **** 
						string[] Customerparts = sup_Name.Split(':');
						if (Customerparts.Length == 4)
						{
							string firstPart = Customerparts[0].Trim();
							string secondPart = Customerparts[1].Trim();
                            string thirdPart = Customerparts[2].Trim();
                            string forthPart = Customerparts[3].Trim();

                            command.Parameters.AddWithValue("@SupID", firstPart);
							command.Parameters.AddWithValue("@SupName", secondPart);
                            command.Parameters.AddWithValue("@SupAddress", thirdPart ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("@SupContact", forthPart ?? (object)DBNull.Value);
                            

                        }

                       
                        command.Parameters.AddWithValue("@GrossDiscount", 0);
                       
                        command.Parameters.AddWithValue("@Narration2", DBNull.Value);
                        command.Parameters.AddWithValue("@TranSource", DBNull.Value);
                        command.Parameters.AddWithValue("@PRORef", DBNull.Value);
                        command.Parameters.AddWithValue("@RTNRef", vType);
                        command.Parameters.AddWithValue("@PurType", purType);

                        command.ExecuteNonQuery();
                    }
                }

                con.Close();

            }


             StorePurchasesInvoiceAccountingEntry(Br_Id, trnDate, vType, Pur_Acc, Credit_Acc, my_narration, Vat_Acc, Tds_Acc, 
                                                    Vds_Acc, Ait_Acc, At_Acc, t_amount_2, t_vat_2, t_tds_2, t_vds_2, t_total_2, purType);

            StorePurchasesInvoiceTransactionLog(editRef, vType, Pur_Acc, t_total_2);



            //***** Create new object to load to Form **************************//

            DateTime myDate = DateTime.Now;


            var myBr = GetAllBranch();
            var mySup = GetAllSupplier();
            var myVat = GetAllVATAcc();
            var myPur = GetAllPurchasesAcc();
            var myCreditAcc = GetAllCreditAcc();
            var myTds = GetAllTDSAcc();
            var myVds = GetAllVDSAcc();
            var myAit = GetAllAITAcc();
            var myAt = GetAllATAcc();
            var myItem = GetAllInvtItem();

            string myVch_PI = create_ref_purchases_invoice(myDate);

            MultiplePurchasesViewModel ModelListSup = new MultiplePurchasesViewModel()
            {
                myBranchList = myBr,
                myReferance_PI = myVch_PI,
                mySupplier = mySup,
                myVATAcc = myVat,
                myPurchasesAcc = myPur,
                myCreditAcc = myCreditAcc,
                myTDSAcc = myTds,
                myVDSAcc = myVds,
                myAITAcc = myAit,
                myATAcc = myAt,
                myInvtItemList = myItem,



            };



           // ViewData["Msg"] = string.Format("Purchases Invoice Saved successfully !!");

            return View("PurchasesInvoice", ModelListSup);



        }



        public IActionResult StorePurchasesInvoiceAccountingEntry(int Br_Id, DateTime trnDate, string Ref, string Pur_Acc, string Credit_Acc, string my_narration,
                                                                  string Vat_Acc, string Tds_Acc, string Vds_Acc, string Ait_Acc, string At_Acc,
                                                                 decimal t_amount_2, decimal t_vat_2, decimal t_tds_2, decimal t_vds_2, decimal t_total_2, string purType)
        {

          

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();


                for (int i = 0; i < 5; i++)
                {
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO AccDetails (BrID,VrType,VrSL,Ref,TDate, AHead, OpositeHead, Amount, Narration, ChNo, ChDate, BName, Narration2) 
                                                            VALUES (@BrID,@VrType,@VrSL,@Ref, @Tdate, @AHead, @OpositeHead, @Amount, @Narration, @ChNo, @ChDate, @BName, @Narration2)", con))
                    {
                        cmd.Parameters.AddWithValue("@BrID", Br_Id);
                        cmd.Parameters.AddWithValue("@VrType", "Purchases Invoice");
                        cmd.Parameters.AddWithValue("@VrSL", i);
                        cmd.Parameters.AddWithValue("@Ref", Ref);
                        cmd.Parameters.AddWithValue("@TDate", trnDate);
                        if (i == 0)
                        {
                            cmd.Parameters.AddWithValue("@AHead", Pur_Acc);
                            cmd.Parameters.AddWithValue("@Amount", t_amount_2);
                            cmd.Parameters.AddWithValue("@OpositeHead", Credit_Acc);
                        }
                        if (i == 1)
                        {
                            cmd.Parameters.AddWithValue("@AHead", Vat_Acc);
                            cmd.Parameters.AddWithValue("@Amount", t_vat_2);
                            cmd.Parameters.AddWithValue("@OpositeHead", Credit_Acc);
                        }
                        if (i == 2)
                        {
                            if (purType == "Local Purchases")
                            {
                                cmd.Parameters.AddWithValue("@AHead", Tds_Acc);
                                cmd.Parameters.AddWithValue("@Amount", -t_tds_2);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@AHead", Ait_Acc);
                                cmd.Parameters.AddWithValue("@Amount", t_tds_2);
                            }
                            
                            cmd.Parameters.AddWithValue("@OpositeHead", Credit_Acc);
                        }
                        if (i == 3)
                        {
                            if (purType == "Local Purchases")
                            {
                                cmd.Parameters.AddWithValue("@AHead", Vds_Acc);
                                cmd.Parameters.AddWithValue("@Amount", -t_vds_2);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@AHead", At_Acc);
                                cmd.Parameters.AddWithValue("@Amount", t_vds_2);
                            }
                           
                            
                            cmd.Parameters.AddWithValue("@OpositeHead", Credit_Acc);
                        }
                        if (i == 4)
                        {
                            cmd.Parameters.AddWithValue("@AHead", Credit_Acc);
                            cmd.Parameters.AddWithValue("@Amount", -t_total_2);
                            cmd.Parameters.AddWithValue("@OpositeHead", Pur_Acc);
                        }

                        cmd.Parameters.AddWithValue("@Narration", my_narration ?? (object)DBNull.Value);

                        cmd.Parameters.AddWithValue("@ChNo", DBNull.Value);
                        cmd.Parameters.AddWithValue("@ChDate", DBNull.Value);
                        cmd.Parameters.AddWithValue("@BName", DBNull.Value);

                        cmd.Parameters.AddWithValue("@Narration2", DBNull.Value);


                        cmd.ExecuteNonQuery();
                    }



                }

                con.Close();


            }

            //********* Delete Zero Discount Amount  ***********
            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();
                string query = "delete from dbo.AccDetails  where Ref = @Ref And Amount = 0";
                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@Ref", Ref);

                cmd.ExecuteNonQuery();
                con.Close();




            }

            return NoContent();

        }



        public IActionResult StorePurchasesInvoiceTransactionLog(string editRef, string Ref, string Pur_Acc, decimal t_total_2)
        {

            if ( string.IsNullOrEmpty(editRef))
            {
                //***** Tranactions Log--Update *******//
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"Insert Into  dbo.TranLogs (IDRef, Details, Amount, UsID, TableName, ActionDate, ActionType) 
                                                         VALUES (@IDRef, @Details, @Amount, @UsID, @TableName, @ActionDate, @ActionType)";
                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@IDRef", Ref);
                    cmd.Parameters.AddWithValue("@Details", Pur_Acc);
                    cmd.Parameters.AddWithValue("@Amount", t_total_2);
                    cmd.Parameters.AddWithValue("@UsID", 0);
                    cmd.Parameters.AddWithValue("@TableName", "InvtDetails");
                    cmd.Parameters.AddWithValue("@ActionDate", DateTime.Now);
                    cmd.Parameters.AddWithValue("@ActionType", "Create");
                    cmd.ExecuteNonQuery();
                    con.Close();
                }

               ViewData["Msg"] = string.Format("Purchases Invoice created successfully!");
            }
            else
            {
                //***** Tranactions Log--Create *******//
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"Insert Into  dbo.TranLogs (IDRef, Details, Amount, UsID, TableName, ActionDate, ActionType) 
                                                         VALUES (@IDRef, @Details, @Amount, @UsID, @TableName, @ActionDate, @ActionType)";
                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@IDRef", Ref);
                    cmd.Parameters.AddWithValue("@Details", Pur_Acc);
                    cmd.Parameters.AddWithValue("@Amount", t_total_2);
                    cmd.Parameters.AddWithValue("@UsID", 0);
                    cmd.Parameters.AddWithValue("@TableName", "InvtDetails");
                    cmd.Parameters.AddWithValue("@ActionDate", DateTime.Now);
                    cmd.Parameters.AddWithValue("@ActionType", "Update");
                    cmd.ExecuteNonQuery();
                    con.Close();
                }

               ViewData["Msg"] = string.Format("Purchases Invoice updated successfully !!");
            }


            return NoContent();

        }







        public List<InvtMaster> GetAllInvtItem()
        {
            List<InvtMaster> ListOfInvtMaster = new List<InvtMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     Id,ItemCode, ItemName, ChGroup, TypeID
                                                    FROM         dbo.InvtMasters
                                                    WHERE     (GStatus = N'AH') ORDER BY ItemName", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    InvtMaster MyInvtMaster = new InvtMaster();

                    //MyInvtMaster.Id = Convert.ToInt32(rdr["Id"]);
                    MyInvtMaster.ItemCode = rdr["ItemCode"].ToString();
                    MyInvtMaster.ItemName = rdr["ItemName"].ToString();
                    //MyInvtMaster.ChGroup = rdr["ChGroup"].ToString();
                    //MyInvtMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

                    ListOfInvtMaster.Add(MyInvtMaster);
                }
                con.Close();

            }

            return ListOfInvtMaster;
        }

        private string create_ref_purchases_invoice(DateTime trnDate)
        {

            var myYear = "";
            var myMonth = "";
            var myRef = "";
            var myDBRef = "";
            var myRef_PI = "";


            if (trnDate != null)
            {
                //myYear = trnDate.Year.ToString().Substring(2);
                myYear = $"{trnDate:yy}";
                myMonth = $"{trnDate:MM}";
                myRef = "PI-" + myYear + "-" + myMonth + "-";
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Ref) AS Ref FROM  dbo.InvtDetails  WHERE Ref LIKE '%' + @Ref + '%'", con))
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
                myRef_PI = myRef + "000";
            }
            else
            {
                myRef_PI = myDBRef;
            }


            return Incr(myRef_PI, 1);

        }

        public List<AccMaster> GetAllATAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Invoice-AT A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }

        public List<AccMaster> GetAllAITAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Invoice-AIT A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }

        public List<AccMaster> GetAllVDSAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Invoice-VDS A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }

        public List<AccMaster> GetAllTDSAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Invoice-TDS A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }
        public List<AccMaster> GetAllCreditAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Purchases Invoice-Credit A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }

        public List<AccMaster> GetAllPurchasesAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Purchases Invoice-Purchases A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }

        public List<AccMaster> GetAllVATAcc()
        {
            List<AccMaster> ListOfData = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     AHead
                                                    FROM         dbo.AccMasters
                                                    WHERE     (AccConfig = N'Invoice-VAT A/C')", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyData = new AccMaster();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.AHead = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }


        //***************************************************//
        //******* 4- Purchases Invoice List   ********//
        //***************************************************//


        public IActionResult PurchasesInvoiceList(DateTime myOpDate, DateTime myClDate)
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
            var myDt = GetPurchasesInvoiceList(myOpDate, myClDate);

            MultiplePurchasesViewModel VchlList = new MultiplePurchasesViewModel()
            {
                myCompany = myCom,
                myVoucherDetails_PI = myDt

            };

            return View("PurchasesInvoiceList", VchlList);
        }


        public List<InvtDetail> GetPurchasesInvoiceList(DateTime OpDate, DateTime ClDate)
        {


            List<InvtDetail> ListOfData = new List<InvtDetail>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     TDate, Ref, SupID, SupName, SUM(Amount + VAT - TDS - VDS) AS Amount
                                                FROM         dbo.InvtDetails
                                                WHERE     (TDate BETWEEN @OpDate AND @ClDate) AND (VrType = N'Purchases Invoice')
                                                GROUP BY TDate, Ref, SupID, SupName", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                cmd.Parameters.AddWithValue("@OpDate", OpDate);
                //cmd.Parameters.AddWithValue("@ClDate", ClDate.AddDays(1)); // **** 1 day is added to avoid time
                cmd.Parameters.AddWithValue("@ClDate", ClDate);

                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    InvtDetail MyData = new InvtDetail();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    //myDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
                    MyData.TDate = Convert.ToDateTime(rdr[0]);
                    MyData.Ref = rdr[1].ToString();
                    MyData.SupID = rdr[2].ToString();
                    MyData.SupName = rdr[3].ToString();
                    MyData.Amount = Convert.ToInt64(rdr[4]);
                    //MyData.GrossDiscount = Convert.ToInt64(rdr[5]);

                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }


		[HttpPost("Purchases/PurchasesInvoiceList")]
		public IActionResult DeletePurchasesInvoice(string Ref, DateTime myOpDate, DateTime myClDate, string sup_name, decimal amount)
		{

			if (!string.IsNullOrEmpty(Ref))
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from dbo.InvtDetails  where Ref = @Ref";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@Ref", Ref);

					cmd.ExecuteNonQuery();
					con.Close();

				}

				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from dbo.AccDetails  where Ref = @Ref";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@Ref", Ref);

					cmd.ExecuteNonQuery();
					con.Close();

				}


				//***** Tranactions Delete Log *******//
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = @"Insert Into  dbo.TranLogs (IDRef, Details, Amount, UsID, TableName, ActionDate, ActionType) 
                                                         VALUES (@IDRef, @Details, @Amount, @UsID, @TableName, @ActionDate, @ActionType)";
					SqlCommand cmd = new SqlCommand(query, con);
					cmd.Parameters.AddWithValue("@IDRef", Ref);
					cmd.Parameters.AddWithValue("@Details", sup_name);
					cmd.Parameters.AddWithValue("@Amount", amount);
					cmd.Parameters.AddWithValue("@UsID", 0);
					cmd.Parameters.AddWithValue("@TableName", "InvtDetails");
					cmd.Parameters.AddWithValue("@ActionDate", DateTime.Now);
					cmd.Parameters.AddWithValue("@ActionType", "Delete");
					cmd.ExecuteNonQuery();
					con.Close();
				}

				ViewData["Msg"] = string.Format("Invoice has deleted successfully !!");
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
			var myDt = GetPurchasesInvoiceList(myOpDate, myClDate);

			MultiplePurchasesViewModel VchlList = new MultiplePurchasesViewModel()
			{
				myCompany = myCom,
				myVoucherDetails_PI = myDt

			};

			return View("PurchasesInvoiceList", VchlList);
		}





        [HttpGet("Purchases/RepPurchasesVoucher")]
        public IActionResult RepSalesVoucher(string Ref)
        {
            var myCom = GetComapnyInfo();
            var myVch = GetPurchasesVoucherDetails(Ref);



            MultiplePurchasesVocherReportViewModel VchDetails = new MultiplePurchasesVocherReportViewModel()
            {
                myCompany = myCom,
                myVoucherDetails = myVch,



            };


            return View("RepPurchasesVoucher", VchDetails);
        }




        public List<InvtDetailForReport> GetPurchasesVoucherDetails(string Ref)
        {


            List<InvtDetailForReport> ListOfData = new List<InvtDetailForReport>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.InvtDetails.BrID, dbo.Branches.BrName, dbo.InvtDetails.VrType, dbo.InvtDetails.VrSL, dbo.InvtDetails.TDate, dbo.InvtDetails.Ref, dbo.InvtDetails.ItemCode, dbo.InvtMasters.ItemName, 
                                                dbo.InvtDetails.Unit, dbo.InvtDetails.Qty, dbo.InvtDetails.Rate, dbo.InvtDetails.Amount, dbo.InvtDetails.VAT, dbo.InvtDetails.TDS, dbo.InvtDetails.VDS, dbo.InvtDetails.AIT, dbo.InvtDetails.SD, 
                                                dbo.InvtDetails.Discount, dbo.InvtDetails.Narration, dbo.InvtDetails.ItemType, dbo.InvtDetails.TranType, dbo.InvtDetails.BatchRef, dbo.InvtDetails.BatchRefDate, dbo.InvtDetails.SupID, 
                                                dbo.InvtDetails.SupName, dbo.InvtDetails.SupContact, dbo.InvtDetails.SupAddress, dbo.InvtDetails.GrossDiscount, dbo.InvtDetails.Narration2, dbo.InvtDetails.TranSource, dbo.InvtDetails.PRORef, 
                                                dbo.InvtDetails.RTNRef, dbo.InvtDetails.PurType
                                                FROM         dbo.InvtDetails INNER JOIN
                                                dbo.InvtMasters ON dbo.InvtDetails.ItemCode = dbo.InvtMasters.ItemCode INNER JOIN
                                                dbo.Branches ON dbo.InvtDetails.BrID = dbo.Branches.BrID
                                                WHERE     (dbo.InvtDetails.Ref = @Ref)", con);


                cmd.CommandType = CommandType.Text;
                con.Open();

                cmd.Parameters.AddWithValue("@Ref", Ref);


                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    InvtDetailForReport MyData = new InvtDetailForReport();

                    MyData.VrType = rdr["VrType"].ToString();
                    MyData.Ref = rdr["Ref"].ToString();
                    MyData.TDate = Convert.ToDateTime(rdr["TDate"]);
                    MyData.BrName = rdr["BrName"].ToString();
                    MyData.SupID = rdr["SupID"].ToString();
                    MyData.SupName = rdr["SupName"].ToString();
                    MyData.SupContact = rdr["SupContact"].ToString();
                    MyData.SupAddress = rdr["SupAddress"].ToString();
                    MyData.ItemCode = rdr["ItemCode"].ToString();
                    MyData.ItemName = rdr["ItemName"].ToString();
                    MyData.Unit = rdr["Unit"].ToString();
                    MyData.Rate = Convert.ToInt64(rdr["Rate"]);
                    MyData.Qty = Convert.ToInt64(rdr["Qty"]);
                    MyData.Discount = Convert.ToInt64(rdr["Discount"]);
                    MyData.Amount = Convert.ToInt64(rdr["Amount"]);
                    MyData.VAT = Convert.ToInt64(rdr["VAT"]);
                    MyData.TDS = Convert.ToInt64(rdr["TDS"]);
                    MyData.VDS = Convert.ToInt64(rdr["VDS"]);
                    MyData.GrossDiscount = Convert.ToInt64(rdr["GrossDiscount"]);
                    MyData.PurType = rdr["PurType"].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;

        }















    }
}
