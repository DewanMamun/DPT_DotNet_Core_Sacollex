using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Identity.Client;
using System.Data;
using System.Diagnostics.Contracts;
using WebHAPSAcc01.Models;



namespace WebHAPSAcc01.Controllers
{
    public class SetupController : Controller
    {

        private readonly ILogger<SetupController> _logger;
        private readonly IConfiguration _configuration;

        public SetupController(ILogger<SetupController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }



        //**************************************//
        //******* 1- Business Create **************//
        //**************************************//


        [HttpGet("Setup/Business")]
        public IActionResult Business(int? id)
        {

            if (id != null)

            {
                Business business = new Business();
                DataTable dtBusiness = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Select * from Businesses where BusID = @BusID";
                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@BusID", id);
                    sqlDa.Fill(dtBusiness);

                    if (dtBusiness.Rows.Count == 1)
                    {
                        business.BusID = Convert.ToInt32(dtBusiness.Rows[0][0].ToString());
                        business.BusName = dtBusiness.Rows[0][1].ToString();
                        business.BusAddress = dtBusiness.Rows[0][2].ToString();
                        business.BusType = dtBusiness.Rows[0][3].ToString();


                    }
                    return View(business);
                }
            }


            return View();
        }







        [HttpPost]
        public IActionResult StoreBusiness(Business business)
        {
            if (business.BusID == 0)
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Insert Into Businesses VALUES(@BusName,@BusAddress,@BusType)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@BusName", business.BusName);

                    if (business.BusAddress == null)
                    {
                        cmd.Parameters.AddWithValue("@BusAddress", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BusAddress", business.BusAddress);
                    }

                    if (business.BusType == null)
                    {
                        cmd.Parameters.AddWithValue("@BusType", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BusType", business.BusType);
                    }

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
                return RedirectToAction("MyMsgSave");

            }
            else
            {

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Update Businesses set BusName=@BusName, BusAddress=@BusAddress, BusType=@BusType Where BusID=@BusID";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@BusID", business.BusID);

                    cmd.Parameters.AddWithValue("@BusName", business.BusName);

                    if (business.BusAddress == null)
                    {
                        cmd.Parameters.AddWithValue("@BusAddress", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BusAddress", business.BusAddress);
                    }
                    if (business.BusType == null)
                    {
                        cmd.Parameters.AddWithValue("@BusType", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BusType", business.BusType);
                    }

                    cmd.ExecuteNonQuery();
                    con.Close();

                }
                return RedirectToAction("MyMsgUpdate");

            }

        }


        public IActionResult myMsgSave()
        {
            ViewData["Msg"] = string.Format("Data Saved successfully!");

            return View("Business");
        }

        public IActionResult myMsgUpdate()
        {
            ViewData["Msg"] = string.Format("Data Updated successfully!");

            return View("Business");
        }


        //**************************************//
        //******* 2- Business List Create *********//
        //**************************************//

        public IActionResult businessList()
        {
            return View();
        }

		[HttpGet("Setup/BusinessList")]
		public IActionResult BusinessList()
		{
			List<Business> ListOfBusiness = new List<Business>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("Select * from Businesses", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

                    Business businessmodel = new Business();
					businessmodel.BusID = Convert.ToInt32(rdr["BusID"]);
					businessmodel.BusName = rdr["BusName"].ToString();
					businessmodel.BusAddress = rdr["BusAddress"].ToString();
					businessmodel.BusType = rdr["BusType"].ToString();
					ListOfBusiness.Add(businessmodel);
				}
				con.Close();



			}

			return View(ListOfBusiness);
		}


		[HttpPost("Setup/BusinessList")]
		public IActionResult Businesslist(int? id)
		{

			if (id != 0)
			{
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = "delete from Businesses  where BusID = @BusID";
					SqlCommand cmd = new SqlCommand(query, con);

					cmd.Parameters.AddWithValue("@BusID", id);

					cmd.ExecuteNonQuery();
					con.Close();

				}

				ViewData["Msg"] = string.Format("Data deleted successfully!");
			}


			//This Next Step is for Reload the Data Again as same View is using for Delete & Listing

			List<Business> ListOfBusiness = new List<Business>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand("Select * from Businesses", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

                    Business businessmodel = new Business();
					businessmodel.BusID = Convert.ToInt32(rdr["BusID"]);
					businessmodel.BusName = rdr["BusName"].ToString();
					businessmodel.BusAddress = rdr["BusAddress"].ToString();
					businessmodel.BusType = rdr["BusType"].ToString();
					ListOfBusiness.Add(businessmodel);
				}
				con.Close();



			}

			return View(ListOfBusiness);

		}



        //**************************************//
        //******* 3- Branch Create ****************//
        //**************************************//


   


        public List<Business> GetAllBusiness()
        {
            List<Business> ListOfBusiness = new List<Business>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT TOP (100) PERCENT BusID, BusName  FROM  dbo.Businesses  ORDER BY BusName", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    Business MyBusiness = new Business();

                    MyBusiness.BusID = Convert.ToInt32(rdr["BusID"]);
                    MyBusiness.BusName = rdr["BusName"].ToString();


                    ListOfBusiness.Add(MyBusiness);
                }
                con.Close();

            }

            return ListOfBusiness;
        }

     



        [HttpGet("Setup/Branch")] /// To get the Branch ID at the time of Update it is mandatory-- It pass optional parameter
        public IActionResult Branch(int? id)
        {
            var listBusiness = GetAllBusiness();


            if (id != null)

            {
                BranchEdit BranchData = new BranchEdit();
                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT TOP (100) PERCENT dbo.Branches.BrID, dbo.Branches.BusID, dbo.Branches.BrName, dbo.Branches.BrAddress,
                                    dbo.Branches.BrContact, dbo.Businesses.BusName FROM dbo.Branches INNER JOIN dbo.Businesses ON dbo.Branches.BusID = dbo.Businesses.BusID
                                    WHERE (dbo.Branches.BrID = @BrID)";

                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@BrID", id);
                    sqlDa.Fill(dt);

                    if (dt.Rows.Count == 1)
                    {
                        BranchData.BrID = Convert.ToInt32(dt.Rows[0]["BrID"].ToString());
                        BranchData.BusID = Convert.ToInt32(dt.Rows[0]["BusID"].ToString());
                        BranchData.BrName = dt.Rows[0]["BrName"].ToString();
                        BranchData.BrAddress = dt.Rows[0]["BrAddress"].ToString();
                        BranchData.BrContact = dt.Rows[0]["BrContact"].ToString();
                        BranchData.BusName = dt.Rows[0]["BusName"].ToString();


                    }
                    
                }

                MultipleBranchViewModel BusinessList1 = new MultipleBranchViewModel()
                {
                    myBusiness = listBusiness,
                    BranchEdit = BranchData

                };


                return View(BusinessList1);
            }

            MultipleBranchViewModel BusinessList2 = new MultipleBranchViewModel()
            {
                myBusiness = listBusiness

            };

            return View(BusinessList2);
        }


        [HttpPost]
        public IActionResult StoreBranch(int? id, int under_bus, string name, string address, string contact)
        {

            if (id == 0)
            {

                bool isSuccess = CkDuplicateBranch(name);

                if (isSuccess)
                {
                    ViewData["Msg"] = string.Format("Duplicate branch name can not create!");

                }
                else
                {
                    using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                    {
                        con.Open();


                        using (SqlCommand cmd = new SqlCommand("INSERT INTO Branches (BusID, BrName, BrAddress, BrContact)" +
                                                                    " VALUES (@BusID, @BrName, @BrAddress, @BrContact)", con))
                        {
                            cmd.Parameters.AddWithValue("@BusID", under_bus);
                            cmd.Parameters.AddWithValue("@BrName", name);
                            if (address != null)
                            {
                                cmd.Parameters.AddWithValue("@BrAddress", address);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@BrAddress", DBNull.Value);
                            }
                            if (contact != null)
                            {
                                cmd.Parameters.AddWithValue("@BrContact", contact);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@BrContact", DBNull.Value);
                            }

                            cmd.ExecuteNonQuery();

                        }


                        con.Close();


                    }

                    ViewData["Msg"] = string.Format("Branch created successfully!");


                }



            }
            else
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "Update Branches set BrName=@BrName, BrAddress=@BrAddress, BrContact=@BrContact, BusID=@BusID Where BrID=@BrID";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@BrID", id);

                    cmd.Parameters.AddWithValue("@BrName", name);

                    if (address == null)
                    {
                        cmd.Parameters.AddWithValue("@BrAddress", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BrAddress", address);
                    }
                    if (contact == null)
                    {
                        cmd.Parameters.AddWithValue("@BrContact", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BrContact", contact);
                    }
                    if (under_bus == 0)
                    {
                        cmd.Parameters.AddWithValue("@BusID", 0);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BusID", under_bus);
                    }

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                ViewData["Msg"] = string.Format("Branch updated successfully!");

            }
           

            var listBusiness = GetAllBusiness();

            MultipleBranchViewModel BranchlList = new MultipleBranchViewModel()
            {
                myBusiness = listBusiness,

            };

           

            return View("Branch", BranchlList);


        }

        private bool CkDuplicateBranch(string? myName)
        {
            bool success = false;


            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "Select BrName From dbo.Branches Where BrName = @BrName";
                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@BrName", myName);
                sqlDa.Fill(dt);

                if (dt.Rows.Count > 0)
                {
                    success = true;
                }

                con.Close();
            }

            return success;
        }


        //**************************************//
        //******* 4- Branch List Create **********//
        //**************************************//

        [HttpGet("Setup/BranchList")]
		public IActionResult branchList()
        {
            var listBranch = GetAllBranch();

			return View(listBranch);
        }


		public List<BranchList> GetAllBranch()
		{
			List<BranchList> ListOfBranch = new List<BranchList>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT TOP (100) PERCENT dbo.Branches.BrID, dbo.Branches.BusID, dbo.Branches.BrName, dbo.Branches.BrAddress,
                                                    dbo.Branches.BrContact, dbo.Businesses.BusName
                                                    FROM dbo.Branches INNER JOIN dbo.Businesses ON dbo.Branches.BusID = dbo.Businesses.BusID
                                                    ORDER BY dbo.Branches.BrID", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					BranchList MyBranchList = new BranchList();

					MyBranchList.BrID = Convert.ToInt32(rdr["BrID"]);
					MyBranchList.BusID = Convert.ToInt32(rdr["BusID"]);
					MyBranchList.BrName = rdr["BrName"].ToString();
					MyBranchList.BrAddress = rdr["BrAddress"].ToString();
					MyBranchList.BrContact = rdr["BrContact"].ToString();
					MyBranchList.BusName = rdr["BusName"].ToString();


					ListOfBranch.Add(MyBranchList);
				}
				con.Close();

			}

			return ListOfBranch;
		}



        [HttpPost("Setup/BranchList")]
        public IActionResult Branchlist(int? id)
        {

            if (id != 0)
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = "delete from dbo.Branches  where BrID = @BrID";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@BrID", id);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                ViewData["Msg"] = string.Format("Branch deleted successfully!");
            }


       

            var listBranch = GetAllBranch();

            return View(listBranch);

           
        }




        //**************************************//
        //******* 8- Under Construction **********//
        //**************************************//


        public IActionResult Company()
        {

            return View();
        }



        //**************************************//
        //******* 8- Under Construction **********//
        //**************************************//


        public IActionResult Dashboard()
        {

            return View();
        }



        //**************************************//
        //******* 9- Under Construction **********//
        //**************************************//


        public IActionResult UnderConstruction()
        {

            return View();
        }






    }
}
