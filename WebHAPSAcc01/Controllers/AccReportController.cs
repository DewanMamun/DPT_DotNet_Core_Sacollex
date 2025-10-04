using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebHAPSAcc01.Controllers
{
	public class AccReportController : Controller
	{

        private readonly ILogger<AccReportController> _logger;
        private readonly IConfiguration _configuration;


        public AccReportController(ILogger<AccReportController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }


        //***************************************************//
        //******* 0- Common Functions, Methods etc   ********//
        //***************************************************//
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



		[HttpGet("AccReport/RepAccountVoucher2")]
		public IActionResult RepAccountVoucher2(string Ref)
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


			return View("RepAccountVoucher2", AccVchDetails);
		}


        private int GetBranchId(string? branch)
        {
            int mybr = 0;


            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "Select BrId From dbo.Branches Where BrName = @BrName";
                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@BrName", branch);
                sqlDa.Fill(dt);

                if (dt.Rows.Count > 0)
                {
                    mybr =   Convert.ToInt32(dt.Rows[0]["BrId"].ToString());
                }

                con.Close();
            }

            return mybr;
        }


        //***************************************************//
        //******* 1- Chart of Accounts  *********************//
        //***************************************************//


        public List<AccMaster> GetTreeData()
		{
			var nodes = new Dictionary<int, AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("SELECT Id, AHead, PrId, GStatus FROM dbo.AccMasters ORDER BY Id", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader reader = cmd.ExecuteReader();

				while (reader.Read())
				{

					var node = new AccMaster
					{
						Id = reader.GetInt32(0),
						AHead = reader.GetString(1),
						PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
						GStatus = reader.GetString(3)
					};
					nodes[node.Id] = node;
				}
				con.Close();


			}

			var rootNodes = new List<AccMaster>();
			foreach (var node in nodes.Values)
			{
				if (node.PrId.HasValue)
				{
					nodes[node.PrId.Value].Children.Add(node);
				}
				else
				{
					rootNodes.Add(node);
				}
			}

			return rootNodes;
		}

		public IActionResult RepChartOfAccFilter()
        {
            
            return View();
        }


		public IActionResult RepChartOfAcc( string option)
		{
			var myCom = GetComapnyInfo();
			var treeData = GetTreeData();


			MultipleAccViewModel AccVchlList = new MultipleAccViewModel()
			{
				myCompany = myCom,
				myTreeNode = treeData,

			};

			return View("RepChartOfAcc", AccVchlList);
		}



		//***************************************************//
		//******* 2- Journal Entries  *********************//
		//***************************************************//

		public List<AccDetails> GetAllJournal(DateTime f_date, DateTime t_date, string option, string branch)
        {
            List<AccDetails> ListOfJournal = new List<AccDetails>();

			if (branch == "All Branches")
            {
				if (option == "All Journal")
				{
					using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
					{
						SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, dbo.AccDetails.OpositeHead, 
                                                      dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, dbo.AccDetails.BRMatch, 
                                                      dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
                                                      FROM         dbo.AccDetails INNER JOIN
                                                                          dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
                                                      WHERE   (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))
                                                      ORDER BY dbo.AccDetails.TDate, dbo.AccDetails.Ref, dbo.AccDetails.VrSL", con);

						cmd.CommandType = CommandType.Text;
						cmd.Parameters.AddWithValue("@OpDate", f_date);
						cmd.Parameters.AddWithValue("@ClDate", t_date);

						con.Open();
						SqlDataReader rdr = cmd.ExecuteReader();

						while (rdr.Read())
						{

							AccDetails myAccDetails = new AccDetails();

							myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
							myAccDetails.BrName = rdr["BrName"].ToString();
							myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
							myAccDetails.Ref = rdr["Ref"].ToString();
							myAccDetails.AHead = rdr["AHead"].ToString();
							myAccDetails.Narration = rdr["Narration"].ToString();
							myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
							ListOfJournal.Add(myAccDetails);
						}
						con.Close();

					}


				}
				else
				{
					using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
					{
						SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, dbo.AccDetails.OpositeHead, 
                                                      dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, dbo.AccDetails.BRMatch, 
                                                      dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
                                                      FROM         dbo.AccDetails INNER JOIN
                                                                          dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
                                                      WHERE   (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (dbo.AccDetails.VrType = @VrType)
                                                      ORDER BY dbo.AccDetails.TDate", con);

						cmd.CommandType = CommandType.Text;
						cmd.Parameters.AddWithValue("@OpDate", f_date);
						cmd.Parameters.AddWithValue("@ClDate", t_date);
						cmd.Parameters.AddWithValue("@VrType", option);
						con.Open();
						SqlDataReader rdr = cmd.ExecuteReader();

						while (rdr.Read())
						{

							AccDetails myAccDetails = new AccDetails();

							myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
							myAccDetails.BrName = rdr["BrName"].ToString();
							myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
							myAccDetails.Ref = rdr["Ref"].ToString();
							myAccDetails.AHead = rdr["AHead"].ToString();
							myAccDetails.Narration = rdr["Narration"].ToString();
							myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
							ListOfJournal.Add(myAccDetails);
						}
						con.Close();

					}


				}

            }


			if (branch != "All Branches")
			{
				if (option == "All Journal")
				{
					using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
					{
						SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, dbo.AccDetails.OpositeHead, 
                                                      dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, dbo.AccDetails.BRMatch, 
                                                      dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
                                                      FROM         dbo.AccDetails INNER JOIN
                                                                          dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
                                                      WHERE   (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102))
														AND (dbo.Branches.BrName = @BrName)
                                                      ORDER BY dbo.AccDetails.TDate", con);

						cmd.CommandType = CommandType.Text;
						cmd.Parameters.AddWithValue("@OpDate", f_date);
						cmd.Parameters.AddWithValue("@ClDate", t_date);
						cmd.Parameters.AddWithValue("@BrName", branch);
						con.Open();
						SqlDataReader rdr = cmd.ExecuteReader();

						while (rdr.Read())
						{

							AccDetails myAccDetails = new AccDetails();

							myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
							myAccDetails.BrName = rdr["BrName"].ToString();
							myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
							myAccDetails.Ref = rdr["Ref"].ToString();
							myAccDetails.AHead = rdr["AHead"].ToString();
							myAccDetails.Narration = rdr["Narration"].ToString();
							myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
							ListOfJournal.Add(myAccDetails);
						}
						con.Close();

					}


				}
				else
				{
					using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
					{
						SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, dbo.AccDetails.OpositeHead, 
                                                      dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, dbo.AccDetails.BRMatch, 
                                                      dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
                                                      FROM         dbo.AccDetails INNER JOIN
                                                                          dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
                                                      WHERE   (TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (dbo.AccDetails.VrType = @VrType)
                                                      AND (dbo.Branches.BrName = @BrName)
													  ORDER BY dbo.AccDetails.TDate", con);

						cmd.CommandType = CommandType.Text;
						cmd.Parameters.AddWithValue("@OpDate", f_date);
						cmd.Parameters.AddWithValue("@ClDate", t_date);
						cmd.Parameters.AddWithValue("@VrType", option);
						cmd.Parameters.AddWithValue("@BrName", branch);
						con.Open();
						SqlDataReader rdr = cmd.ExecuteReader();

						while (rdr.Read())
						{

							AccDetails myAccDetails = new AccDetails();

							myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
							myAccDetails.BrName = rdr["BrName"].ToString();
							myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
							myAccDetails.Ref = rdr["Ref"].ToString();
							myAccDetails.AHead = rdr["AHead"].ToString();
							myAccDetails.Narration = rdr["Narration"].ToString();
							myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
							ListOfJournal.Add(myAccDetails);
						}
						con.Close();

					}


				}
			}
				



            return ListOfJournal;

        }

        public IActionResult RepJournalFilter()
		{
            var myCom = GetComapnyInfo();
            var myBr = GetAllBranch();
            //var myDt = GetReceiptVoucherList(myOpDate, myClDate);

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
                myCompany = myCom,
                // myAccDetails = myDt
                myBranchList = myBr,
            };

            return View("RepJournalFilter", AccVchlList);
        }


        public IActionResult RepJournal(DateTime f_date, DateTime t_date, string option, string branch)
        {
            var myCom = GetComapnyInfo();
           
            var myJrl = GetAllJournal(f_date, t_date, option, branch);

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myAccDetails = myJrl,
                
            };

            return View("RepJournal", AccVchlList);
        }



        //***************************************************//
        //******* 3- Accounts Ledger  *********************//
        //***************************************************//

        public List<AccMaster> GetAllAccHead()
        {
            List<AccMaster> ListOfAccHead= new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT Id, AHead, TypeID FROM dbo.AccMasters  WHERE (GStatus = N'AH') order by AHead", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyAccMaster = new AccMaster();

                    MyAccMaster.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccMaster.AHead = rdr["AHead"].ToString();
                    MyAccMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

                    ListOfAccHead.Add(MyAccMaster);
                }
                con.Close();

            }

            return ListOfAccHead;
        }


		public List<AccMaster> GetAllCashAccHead()
		{
			List<AccMaster> ListOfAccHead = new List<AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("SELECT Id, AHead, TypeID FROM dbo.AccMasters  WHERE (GStatus = N'AH') AND (TypeID = 6) order by AHead", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccMaster MyAccMaster = new AccMaster();

					MyAccMaster.Id = Convert.ToInt32(rdr["Id"]);
					MyAccMaster.AHead = rdr["AHead"].ToString();
					MyAccMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

					ListOfAccHead.Add(MyAccMaster);
				}
				con.Close();

			}

			return ListOfAccHead;
		}

		public List<AccMaster> GetAllBankAccHead()
		{
			List<AccMaster> ListOfAccHead = new List<AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("SELECT Id, AHead, TypeID FROM dbo.AccMasters  WHERE (GStatus = N'AH') AND (TypeID = 7) order by AHead", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccMaster MyAccMaster = new AccMaster();

					MyAccMaster.Id = Convert.ToInt32(rdr["Id"]);
					MyAccMaster.AHead = rdr["AHead"].ToString();
					MyAccMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

					ListOfAccHead.Add(MyAccMaster);
				}
				con.Close();

			}

			return ListOfAccHead;
		}
		private decimal GetOpeningBalance(DateTime f_date, string account, string branch)
		{
			decimal myOpening = 0;

			int br_id = 0;

			if (!string.IsNullOrEmpty(branch))
			{
				br_id = GetBranchId(branch);
			}

			if (br_id == 0) 
			{

				DataTable dt = new DataTable();

				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();

					string query = @"SELECT     SUM(Amount) AS Opening
								FROM         dbo.AccDetails
								WHERE     (AHead = @AHead) AND (TDate < CONVERT(DATETIME, @OpDate, 102))";

					SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
					sqlDa.SelectCommand.Parameters.AddWithValue("@OpDate", f_date);
					sqlDa.SelectCommand.Parameters.AddWithValue("@AHead", account);

					sqlDa.Fill(dt);

					if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
					{
						myOpening = Convert.ToInt64(dt.Rows[0][0].ToString());
					}

					con.Close();
				}
			}
			else
			{

				DataTable dt = new DataTable();

				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();

					string query = @"SELECT     SUM(Amount) AS Opening
								FROM         dbo.AccDetails
								WHERE     (AHead = @AHead) AND (TDate < CONVERT(DATETIME, @OpDate, 102)) AND  (BrID = @BrID)";

					SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
					sqlDa.SelectCommand.Parameters.AddWithValue("@BrID", br_id);
					sqlDa.SelectCommand.Parameters.AddWithValue("@OpDate", f_date);
					sqlDa.SelectCommand.Parameters.AddWithValue("@AHead", account);

					sqlDa.Fill(dt);

					if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
					{
						myOpening = Convert.ToInt64(dt.Rows[0][0].ToString());
					}

					con.Close();
				}
			}


			return myOpening;
		}


		public List<AccDetails> GetLedgerAccount(DateTime f_date, DateTime t_date, string account, string branch)
		{
            List<AccDetails> ListOfledger = new List<AccDetails>();

			int br_id = 0;

			if (!string.IsNullOrEmpty(branch))
			{
				br_id = GetBranchId(branch);
			}

			if( br_id == 0 )
			{

				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, 
													dbo.AccDetails.OpositeHead, dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, 
																		  dbo.AccDetails.BRMatch, dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
													FROM         dbo.AccDetails INNER JOIN
																		  dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
													WHERE     (dbo.AccDetails.TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (dbo.AccDetails.AHead = @Ahead)
													ORDER BY dbo.AccDetails.TDate, dbo.AccDetails.Ref", con);

					cmd.CommandType = CommandType.Text;
					cmd.Parameters.AddWithValue("@OpDate", f_date);
					cmd.Parameters.AddWithValue("@ClDate", t_date);
					cmd.Parameters.AddWithValue("@AHead", account);

					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						AccDetails myAccDetails = new AccDetails();

						myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
						myAccDetails.BrName = rdr["BrName"].ToString();
						myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
						myAccDetails.Ref = rdr["Ref"].ToString();
						myAccDetails.AHead = rdr["AHead"].ToString();
						myAccDetails.OpositeHead = rdr["OpositeHead"].ToString();
						myAccDetails.Narration = rdr["Narration"].ToString();
						myAccDetails.ChNo = rdr["ChNo"].ToString();

						if (! rdr.IsDBNull("ChDate"))
						{
							myAccDetails.ChDate = Convert.ToDateTime(rdr["ChDate"]);
						}
						
						
						myAccDetails.BName = rdr["BName"].ToString();
						myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
						ListOfledger.Add(myAccDetails);
					}
					con.Close();

				}
			}else
			{

				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccDetails.BrID, dbo.Branches.BrName, dbo.AccDetails.VrType, dbo.AccDetails.VrSL, dbo.AccDetails.Ref, dbo.AccDetails.TDate, dbo.AccDetails.AHead, 
													dbo.AccDetails.OpositeHead, dbo.AccDetails.Amount, dbo.AccDetails.ChNo, dbo.AccDetails.ChDate, dbo.AccDetails.BName, dbo.AccDetails.Narration, dbo.AccDetails.Narration2, 
																		  dbo.AccDetails.BRMatch, dbo.AccDetails.BRMonth, dbo.AccDetails.SubID, dbo.AccDetails.SubHead
													FROM         dbo.AccDetails INNER JOIN
																		  dbo.Branches ON dbo.AccDetails.BrID = dbo.Branches.BrID
													WHERE     (dbo.AccDetails.TDate BETWEEN CONVERT(DATETIME, @OpDate, 102) AND CONVERT(DATETIME, @ClDate, 102)) AND (dbo.AccDetails.AHead = @Ahead) AND (dbo.AccDetails.BrID= @BrID)
													ORDER BY dbo.AccDetails.TDate, dbo.AccDetails.Ref", con);

					cmd.CommandType = CommandType.Text;

					cmd.Parameters.AddWithValue("@BrId", br_id);
					cmd.Parameters.AddWithValue("@OpDate", f_date);
					cmd.Parameters.AddWithValue("@ClDate", t_date);
					cmd.Parameters.AddWithValue("@AHead", account);

					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						AccDetails myAccDetails = new AccDetails();

						myAccDetails.BrID = Convert.ToInt32(rdr["BrID"]);
						myAccDetails.BrName = rdr["BrName"].ToString();
						myAccDetails.TDate = Convert.ToDateTime(rdr["TDate"]);
						myAccDetails.Ref = rdr["Ref"].ToString();
						myAccDetails.AHead = rdr["AHead"].ToString();
						myAccDetails.OpositeHead = rdr["OpositeHead"].ToString();
						myAccDetails.Narration = rdr["Narration"].ToString();
						myAccDetails.Amount = Convert.ToInt64(rdr["Amount"]);
						ListOfledger.Add(myAccDetails);
					}
					con.Close();

				}
			}




			return ListOfledger;
        }



        public IActionResult RepLedgerFilter()
        {
            var myCom = GetComapnyInfo();
            var myBr = GetAllBranch();
            var myAccHD = GetAllAccHead();

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myBranchList = myBr,
				myAccMaster = myAccHD,	
				
				
            };

            return View("RepLedgerFilter", AccVchlList);
        }



		public IActionResult RepLedger(DateTime f_date, DateTime t_date, string account, string branch)
		{
			var myCom = GetComapnyInfo();
			var myOp = GetOpeningBalance(f_date, account, branch);
			var myLedger = GetLedgerAccount(f_date, t_date, account, branch);

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myOpeningBalance = myOp,
				myAccDetails = myLedger,
				

			};

			return View("RepLedger", AccVchlList);
		}

		//***************************************************//
		//******* 4- Cash Book  *********************//
		//***************************************************//

		public IActionResult RepCashBookFilter()
		{
			var myCom = GetComapnyInfo();
			var myBr = GetAllBranch();
			var myAccHD = GetAllCashAccHead();

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myBranchList = myBr,
				myAccMaster = myAccHD,


			};

			return View("RepCashBookFilter", AccVchlList);
		}

		public IActionResult RepCashBook(DateTime f_date, DateTime t_date, string account, string branch)
		{
			var myCom = GetComapnyInfo();
			var myOp = GetOpeningBalance(f_date, account, branch);
			var myLedger = GetLedgerAccount(f_date, t_date, account, branch);

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myOpeningBalance = myOp,
				myAccDetails = myLedger,


			};

			return View("RepCashBook", AccVchlList);
		}


		//***************************************************//
		//******* 4- Bank Book  *********************//
		//***************************************************//

		public IActionResult RepBankBookFilter()
		{
			var myCom = GetComapnyInfo();
			var myBr = GetAllBranch();
			var myAccHD = GetAllBankAccHead();

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myBranchList = myBr,
				myAccMaster = myAccHD,


			};

			return View("RepBankBookFilter", AccVchlList);
		}

		public IActionResult RepBankBook(DateTime f_date, DateTime t_date, string account, string branch)
		{
			var myCom = GetComapnyInfo();
			var myOp = GetOpeningBalance(f_date, account, branch);
			var myLedger = GetLedgerAccount(f_date, t_date, account, branch);

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myOpeningBalance = myOp,
				myAccDetails = myLedger,


			};

			return View("RepBankBook", AccVchlList);
		}




		//***************************************************//
		//******* 7- Trial Balance  *********************//
		//***************************************************//

		public List<AccMaster> GetTreeDataForTB( int withzero)
		{
			var nodes = new Dictionary<int, AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				if (withzero == 0)
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters  WHERE  (OpBal + Debit - Credit <> 0)
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}
				else
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters 
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}
			
			
				con.Close();


			}

			var rootNodes = new List<AccMaster>();
			foreach (var node in nodes.Values)
			{
				if (node.PrId.HasValue)
				{
					nodes[node.PrId.Value].Children.Add(node);
				}
				else
				{
					rootNodes.Add(node);
				}
			}

			return rootNodes;
		}


		public List<AccMaster> GetTotalBalanceOfTB()
		{
			List<AccMaster> ListOfBanance = new List<AccMaster>();

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     SUM(OpBal) AS Opening, SUM(Debit) AS Debit, SUM(Credit) AS Credit
												FROM         dbo.AccMasters
												WHERE     (GStatus = N'AH')", con);

				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccMaster mybal = new AccMaster();

					mybal.OpBal = Convert.ToInt64(rdr["Opening"]);
					mybal.Debit = Convert.ToInt64(rdr["Debit"]);
					mybal.Credit = Convert.ToInt64(rdr["Credit"]);

					ListOfBanance.Add(mybal);
				}
				con.Close();

			}

			return ListOfBanance;

		}


		

        public List<TrialBalAccOnly> GetTBalAccOnlyAssets(int withzero)
        {
            List<TrialBalAccOnly> ListOfAcc = new List<TrialBalAccOnly>();


			if (withzero == 0)
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.OpBal + dbo.AccMasters.Debit - dbo.AccMasters.Credit <> 0) AND (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Assets')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}

			}
			else
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Assets')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}
			}

           

            return ListOfAcc;

        }



		public List<TrialBalAccOnly> GetTBalAccOnlyLiabilities(int withzero)
		{
			List<TrialBalAccOnly> ListOfAcc = new List<TrialBalAccOnly>();

			if (withzero == 0)
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.OpBal + dbo.AccMasters.Debit - dbo.AccMasters.Credit <> 0) AND (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Liabilities')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}
			}
			else
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE      (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Liabilities')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}

			}

				

			return ListOfAcc;

		}


		public List<TrialBalAccOnly> GetTBalAccOnlyIncome(int withzero)
		{
			List<TrialBalAccOnly> ListOfAcc = new List<TrialBalAccOnly>();


			if (withzero == 0)
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.OpBal + dbo.AccMasters.Debit - dbo.AccMasters.Credit <> 0) AND (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Income')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}
			}
			else
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE      (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Income')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}

			}
			

			return ListOfAcc;

		}



		public List<TrialBalAccOnly> GetTBalAccOnlyExpenses(int withzero)
		{
			List<TrialBalAccOnly> ListOfAcc = new List<TrialBalAccOnly>();


			if (withzero == 0)
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.OpBal + dbo.AccMasters.Debit - dbo.AccMasters.Credit <> 0) AND (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Expenses')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}
			}
			else
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.PrId, dbo.AccMasters.GStatus, dbo.AccMasters.OpBal, dbo.AccMasters.Debit, dbo.AccMasters.Credit, 
																	  dbo.AccType.TBalanceType
												FROM         dbo.AccMasters INNER JOIN
																	  dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
												WHERE     (dbo.AccMasters.GStatus = N'AH') AND (dbo.AccType.TBalanceType = N'Expenses')
												ORDER BY dbo.AccMasters.Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader rdr = cmd.ExecuteReader();

					while (rdr.Read())
					{

						TrialBalAccOnly myTB = new TrialBalAccOnly();

						myTB.Id = Convert.ToInt32(rdr["Id"]);
						myTB.AHead = rdr["AHead"].ToString();
						myTB.PrId = Convert.ToInt32(rdr["PrId"]);
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.GStatus = rdr["GStatus"].ToString();
						myTB.OpBal = Convert.ToInt64(rdr["OpBal"]);
						myTB.Debit = Convert.ToInt64(rdr["Debit"]);
						myTB.Credit = Convert.ToInt64(rdr["Credit"]);
						myTB.TBalanceType = rdr["TBalanceType"].ToString();

						ListOfAcc.Add(myTB);
					}
					con.Close();

				}
			}
				

			return ListOfAcc;

		}





		public IActionResult RepTrialBalanceFilter()
        {
            var myCom = GetComapnyInfo();
            var myBr = GetAllBranch();

            //var myDt = GetReceiptVoucherList(myOpDate, myClDate);

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myBranchList = myBr,
            };

            return View("RepTrialBalanceFilter", AccVchlList);
        }




        public IActionResult RepTrialBalance(DateTime f_date, DateTime t_date, string option, string branch, int withzero)
        {

			int br_id = 0;

			if (!string.IsNullOrEmpty(branch))
			{
				br_id = GetBranchId(branch);
			}

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SPTrialBalance", con);

                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                cmd.Parameters.AddWithValue("@BrID", br_id);
                cmd.Parameters.AddWithValue("@OpDate", f_date);
                cmd.Parameters.AddWithValue("@ClDate", t_date);

                cmd.ExecuteReader();


                con.Close();

            }

            //*** Loading data ************

            var myCom = GetComapnyInfo();
			var treeData = GetTreeDataForTB(withzero);
            var totalBal = GetTotalBalanceOfTB();

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
				myTreeNode = treeData,
                myAccMaster = totalBal,

            };

            return View("RepTrialBalance", AccVchlList);
        }


        public IActionResult RepTrialBalance2(DateTime f_date, DateTime t_date, string option, string branch, int withzero)
        {

            int br_id = 0;

            if (!string.IsNullOrEmpty(branch))
            {
                br_id = GetBranchId(branch);
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SPTrialBalance", con);

                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                cmd.Parameters.AddWithValue("@BrID", br_id);
                cmd.Parameters.AddWithValue("@OpDate", f_date);
                cmd.Parameters.AddWithValue("@ClDate", t_date);

                cmd.ExecuteReader();


                con.Close();

            }

            //*** Loading data ************

            var myCom = GetComapnyInfo();
            var totalBal = GetTotalBalanceOfTB();
			var myTBAssets = GetTBalAccOnlyAssets(withzero);
			var myTBLiab = GetTBalAccOnlyLiabilities(withzero);
			var myTBIncome = GetTBalAccOnlyIncome(withzero);
			var myTBExp = GetTBalAccOnlyExpenses(withzero);

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myAccMaster = totalBal,
				myTBAccOnlyAssets = myTBAssets,	
				myTBAccOnlyLiabilities = myTBLiab,
				myTBAccOnlyIncome = myTBIncome,
				myTBAccOnlyExpenses = myTBExp,


			};

            return View("RepTrialBalance2", AccVchlList);
        }





		//***************************************************//
		//******* 8- Profit & Loss Accounts******************//
		//***************************************************//

		public List<AccMaster> GetTreeDataForPL(int withzero)
		{
			var nodes = new Dictionary<int, AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				if (withzero == 0)
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters  WHERE  (OpBal + Debit - Credit <> 0) AND (TypeID > 12)
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}
				else
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters WHERE  (TypeID > 12)
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}


				con.Close();


			}

			var rootNodes = new List<AccMaster>();
			foreach (var node in nodes.Values)
			{
				if (node.PrId.HasValue)
				{
					nodes[node.PrId.Value].Children.Add(node);
				}
				else
				{
					rootNodes.Add(node);
				}
			}

			return rootNodes;
		}


		public List<AccMaster> GetTotalBalanceOfPL()
		{
			List<AccMaster> ListOfBanance = new List<AccMaster>();

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     SUM(OpBal) AS Opening, SUM(Debit) AS Debit, SUM(Credit) AS Credit
												FROM         dbo.AccMasters
												WHERE     (GStatus = N'AH') AND (TypeID > 12)", con);

				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccMaster mybal = new AccMaster();

					mybal.OpBal = Convert.ToInt64(rdr["Opening"]);
					mybal.Debit = Convert.ToInt64(rdr["Debit"]);
					mybal.Credit = Convert.ToInt64(rdr["Credit"]);

					ListOfBanance.Add(mybal);
				}
				con.Close();

			}

			return ListOfBanance;

		}




		public IActionResult RepPLAccountsFilter()
        {

            var myCom = GetComapnyInfo();
            var myBr = GetAllBranch();

            //var myDt = GetReceiptVoucherList(myOpDate, myClDate);

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myBranchList = myBr,
            };

            return View("RepPLAccountsFilter", AccVchlList);
        }




        public IActionResult RepPLAccounts(DateTime f_date, DateTime t_date, string option, string branch, int withzero)
        {

            int br_id = 0;

            if (!string.IsNullOrEmpty(branch))
            {
                br_id = GetBranchId(branch);
            }

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SPTrialBalance", con);

                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                cmd.Parameters.AddWithValue("@BrID", br_id);
                cmd.Parameters.AddWithValue("@OpDate", f_date);
                cmd.Parameters.AddWithValue("@ClDate", t_date);

                cmd.ExecuteReader();


                con.Close();

            }

            //*** Loading data ************

            var myCom = GetComapnyInfo();
            var treeData = GetTreeDataForPL(withzero);
            var totalBal = GetTotalBalanceOfPL();

            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myTreeNode = treeData,
                myAccMaster = totalBal,

            };

            return View("RepPLAccounts", AccVchlList);
        }




		//***************************************************//
		//******* 9- Balance Sheet******************//
		//***************************************************//

		public List<AccMaster> GetTreeDataForBS(int withzero)
		{
			var nodes = new Dictionary<int, AccMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				if (withzero == 0)
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters  WHERE  (OpBal + Debit - Credit <> 0) AND (TypeID < 13)
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}
				else
				{
					SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, AHead, PrId, GStatus, OpBal, Debit, Credit
												FROM         dbo.AccMasters WHERE  (TypeID < 13)
												ORDER BY Id", con);
					cmd.CommandType = CommandType.Text;
					con.Open();
					SqlDataReader reader = cmd.ExecuteReader();
					while (reader.Read())
					{

						var node = new AccMaster
						{
							Id = reader.GetInt32(0),
							AHead = reader.GetString(1),
							PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
							GStatus = reader.GetString(3),
							OpBal = reader.GetDouble(4),
							Debit = reader.GetDouble(5),
							Credit = reader.GetDouble(6)


						};
						nodes[node.Id] = node;
					}
				}


				con.Close();


			}

			var rootNodes = new List<AccMaster>();
			foreach (var node in nodes.Values)
			{
				if (node.PrId.HasValue)
				{
					nodes[node.PrId.Value].Children.Add(node);
				}
				else
				{
					rootNodes.Add(node);
				}
			}

			return rootNodes;
		}


		public List<AccMaster> GetTotalBalanceOfBS()
		{
			List<AccMaster> ListOfBanance = new List<AccMaster>();

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     SUM(OpBal) AS Opening, SUM(Debit) AS Debit, SUM(Credit) AS Credit
												FROM         dbo.AccMasters
												WHERE     (GStatus = N'AH') AND (TypeID < 13)", con);

				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccMaster mybal = new AccMaster();

					mybal.OpBal = Convert.ToInt64(rdr["Opening"]);
					mybal.Debit = Convert.ToInt64(rdr["Debit"]);
					mybal.Credit = Convert.ToInt64(rdr["Credit"]);

					ListOfBanance.Add(mybal);
				}
				con.Close();

			}

			return ListOfBanance;

		}


		public IActionResult RepBalanceSheetFilter()
        {

            var myCom = GetComapnyInfo();
            var myBr = GetAllBranch();


            MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
            {
                myCompany = myCom,
                myBranchList = myBr,
            };

            return View("RepBalanceSheetFilter", AccVchlList);
        }


		public IActionResult RepBalanceSheet(DateTime f_date, DateTime t_date, string option, string branch, int withzero)
		{

			int br_id = 0;

			if (!string.IsNullOrEmpty(branch))
			{
				br_id = GetBranchId(branch);
			}

			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("SPTrialBalance", con);

				cmd.CommandType = CommandType.StoredProcedure;
				con.Open();

				cmd.Parameters.AddWithValue("@BrID", br_id);
				cmd.Parameters.AddWithValue("@OpDate", f_date);
				cmd.Parameters.AddWithValue("@ClDate", t_date);

				cmd.ExecuteReader();


				con.Close();

			}

			//*** Loading data ************

			var myCom = GetComapnyInfo();
			var treeData = GetTreeDataForBS(withzero);
			var totalBal = GetTotalBalanceOfBS();

			MultipleJournalReportViewModel AccVchlList = new MultipleJournalReportViewModel()
			{
				myCompany = myCom,
				myTreeNode = treeData,
				myAccMaster = totalBal,

			};

			return View("RepBalanceSheet", AccVchlList);
		}













	}


}
