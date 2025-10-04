using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.VisualBasic;
using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using WebHAPSAcc01.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace WebHAPSAcc01.Controllers
{
    public class AccountsController : Controller
    {

        

        private readonly ILogger<AccountsController> _logger;
        private readonly IConfiguration _configuration;
       

        public AccountsController(ILogger<AccountsController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }






        //**************************************//
        //******* 1- Accounts Group Create ********//
        //**************************************//


        [HttpGet("Accounts/AccGroup")]
        public IActionResult AccGroup(int Id)
        {


            var myType = GetAllAccType();

            var myMaster = GetAllAccMaster();

            var treeData = GetTreeData();

            var myGrp = GetAccGroupByID(Id);


            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData,
                myAccGroupById = myGrp
        

            };



            return View(AccModelList);
        }

		public List<AccGroup> GetAccGroupByID(int Id)
		{
			List<AccGroup> ListOfAccGroup = new List<AccGroup>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.TypeID, dbo.AccType.TypeHead, dbo.AccMasters.ChGroup
                                                    FROM         dbo.AccMasters INNER JOIN
                                                                          dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
                                                    WHERE     (dbo.AccMasters.Id = @Id)", con);
				cmd.CommandType = CommandType.Text;
				cmd.Parameters.AddWithValue("@Id", Id);
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

                    AccGroup MyAccGroup = new AccGroup();

                    MyAccGroup.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccGroup.AHead = rdr["AHead"].ToString();
                    MyAccGroup.TypeId = Convert.ToInt32(rdr["TypeId"]);
                    MyAccGroup.TypeHead = rdr["TypeHead"].ToString();
                    MyAccGroup.ChGroup = rdr["ChGroup"].ToString();


                    ListOfAccGroup.Add(MyAccGroup);
				}
				con.Close();

			}

			return ListOfAccGroup;
		}

		public List<AccType> GetAllAccType()
        {
            List<AccType> ListOfAccType = new List<AccType>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("Select * from AccType order by TypeHead", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                   AccType MyAccType = new AccType();

                    MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyAccType.TypeHead = rdr["TypeHead"].ToString();
                    MyAccType.BSheetType = rdr["BSheetType"].ToString();
                    MyAccType.PLType = rdr["PLType"].ToString();
                    MyAccType.CashFlowType = rdr["CashFlowType"].ToString();
                    MyAccType.TBalanceType = rdr["TBalanceType"].ToString();
                    MyAccType.PLType = rdr["PLType"].ToString();

                    ListOfAccType.Add(MyAccType);
                }
                con.Close();

            }

            return ListOfAccType;
        }

        public List<AccMaster> GetAllAccMaster()
        {
            List<AccMaster> ListOfAccMaster = new List<AccMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
				SqlCommand cmd = new SqlCommand("SELECT Id, AHead, TypeID FROM dbo.AccMasters  WHERE (GStatus = N'GR') AND (PrId > 0) order by AHead", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccMaster MyAccMaster = new AccMaster();

                    MyAccMaster.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccMaster.AHead = rdr["AHead"].ToString();
                    MyAccMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

                    ListOfAccMaster.Add(MyAccMaster);
                }
                con.Close();

            }

            return ListOfAccMaster;
        }

       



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



        [HttpPost]
        public IActionResult StoreAccGroup(AccMaster accmaster, string grp_name, int? gID)
        {

            if(gID == 0)
            {
                bool isSuccess = DuplicateGoupNameCK(accmaster.AHead);

                if (isSuccess)
                {
                    return RedirectToAction("myMsgDuplicateAccGroup");

                }

                int myID = GetMaxAccId();
                myID = myID + 1;

                //*** This Code is for divide string into two parts and get the value of first part and second part
                var getPrId = grp_name; // get the value from view
                char separator = ':';
                string[] parts = getPrId.Split(separator);
                var myPrId = parts.Length > 0 ? parts[0] : string.Empty;
                var myChGroup = parts.Length > 0 ? parts[1] : string.Empty;

                //ViewData["Ck"] = myPrId;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();

                    string query = "Insert Into  dbo.AccMasters (Id, AHead, TypeID, PrID, GStatus, ChGroup) VALUES(@Id,@AHead,@TypeID,@PrId, @GStatus, @ChGroup)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", myID);
                    cmd.Parameters.AddWithValue("@AHead", accmaster.AHead);
                    cmd.Parameters.AddWithValue("@TypeID", accmaster.TypeID);
                    cmd.Parameters.AddWithValue("@PrId", myPrId);
                    cmd.Parameters.AddWithValue("@GStatus", "GR");
                    cmd.Parameters.AddWithValue("@ChGroup", myChGroup);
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
                    string query = "Update dbo.AccMasters set AHead=@AHead, TypeID=@TypeID Where Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", gID);
                    cmd.Parameters.AddWithValue("@AHead", accmaster.AHead);
                    cmd.Parameters.AddWithValue("@TypeID", accmaster.TypeID);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                //***** Update the type of all the Accounts group and Head *********

             
                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT  Id, AHead, PrId, TypeID
                                    FROM         dbo.AccMasters
                                    WHERE     (PrId = @PrId)";
                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@PrId", gID);
                    sqlDa.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                            {
                                con1.Open();
                                string query1 = "Update dbo.AccMasters set  TypeID=@TypeID Where PrId=@PrId";
                                SqlCommand cmd1 = new SqlCommand(query1, con1);

                                cmd1.Parameters.AddWithValue("@PrId", gID);
                                cmd1.Parameters.AddWithValue("@TypeID", accmaster.TypeID);

                                cmd1.ExecuteNonQuery();
                                con1.Close();

                            }

                        }

                    con.Close() ;    
                }


                return RedirectToAction("MyMsgUpdate");

            }

        }


        public IActionResult myMsgSave()
        {
            
            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData


            };


            ViewData["Msg"] = string.Format("Accouts group created successfully!");

            return View("AccGroup", AccModelList);
        }



        public IActionResult myMsgUpdate()

        {
            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData


            };

            ViewData["Msg"] = string.Format("Accouts group updated successfully!");

            return View("AccGroup", AccModelList);
        }

        public IActionResult myMsgDuplicateAccGroup()
        {
            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData


            };

            ViewData["Msg"] = string.Format("Duplicate accounts group/head can not save!");

            return View("AccGroup", AccModelList);
        }



        private int GetMaxAccId()
        {
            int accID = 0;


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Id) AS Id  FROM dbo.AccMasters", con))
                {
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        accID = reader.GetInt32(0);
                        //patient.Code = reader.GetString(1);
                    }

                }

                con.Close();

            }

            return accID;
        }

        private bool DuplicateGoupNameCK(string? AHead)
        {
            bool success = false;

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "Select AHead From dbo.AccMasters Where AHead = @AHead";
                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@AHead", AHead);
                sqlDa.Fill(dt);

                if (dt.Rows.Count == 1)
                {
                    success = true;
                }

                con.Close();
            }

            return success;
        }


		//**************************************//
		//****** 2- Accounts Group List ********//
		//**************************************//


		[HttpGet("Accounts/AccGroupList")]
		public IActionResult AccGroupList()
		{
			var myGroup = GetAllAccGroup();

			return View(myGroup);
		}



        public List<AccGroup> GetAllAccGroup()
        {
            List<AccGroup> ListOfAccGroup = new List<AccGroup>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.ChGroup, dbo.AccType.TypeHead
                                                    FROM         dbo.AccMasters INNER JOIN
                                                                          dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
                                                    WHERE     (dbo.AccMasters.GStatus = N'GR')
                                                    ORDER BY dbo.AccMasters.Id", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccGroup MyAccGroup = new AccGroup();

                    MyAccGroup.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccGroup.AHead = rdr["AHead"].ToString();
                    MyAccGroup.ChGroup = rdr["ChGroup"].ToString();
                    MyAccGroup.TypeHead = rdr["TypeHead"].ToString();

                    ListOfAccGroup.Add(MyAccGroup);
                }
                con.Close();

            }

            return ListOfAccGroup;
        }



        [HttpPost("Accounts/AccGroupList")]
        public IActionResult DeleteAccGroup(int? Id)
        {

            if (Id != 0)
            {
                // **** Checking any data lying under the group****
                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT  Id, AHead, PrId, TypeID
                                    FROM         dbo.AccMasters
                                    WHERE     (PrId = @PrId)";
                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@PrId", Id);
                    sqlDa.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        ViewData["Msg"] = string.Format("Data found under the group can not delete!");

                    }
                    else
                    {
                        using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                        {
                            con1.Open();
                            string query1 = "delete from AccMasters  where Id = @Id";
                            SqlCommand cmd1 = new SqlCommand(query1, con1);

                            cmd1.Parameters.AddWithValue("@Id", Id);

                            cmd1.ExecuteNonQuery();
                            con1.Close();

                        }

                        ViewData["Msg"] = string.Format("Accounts group deleted successfully!");
                    }

                    con.Close();
                }

               

               
            }


            //This Next Step is for Reload the Data Again as same View is using for Delete & Listing

            var myGroup = GetAllAccGroup();


            return View("AccGroupList", myGroup);

        }





        //*****************************************//
        //*** 3- Accounts Head Create ****************//
        //*****************************************//



        [HttpGet("Accounts/AccHead")]
        public IActionResult AccHead(int Id)
        {
            var myType = GetAllAccType();

            var myMaster = GetAllAccMaster();

            var treeData = GetTreeData();

            var myHead = GetAccHeadForEdit(Id);

            var myAccConfig = GetAllAccConfig();


            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData,
                myAccGroupById = myHead,
                myAccConfig = myAccConfig


            };



            return View(AccModelList);
        }


        public List<AccConfig> GetAllAccConfig()
        {
            List<AccConfig> ListOfData = new List<AccConfig>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT ModuleName
                                                FROM         dbo.AccConfig
                                                ORDER BY Id", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccConfig MyData = new AccConfig();

                    //MyAccType.TypeID = Convert.ToInt32(rdr["TypeID"]);
                    MyData.ModuleName = rdr[0].ToString();


                    ListOfData.Add(MyData);
                }
                con.Close();

            }

            return ListOfData;
        }



        [HttpPost]
        public IActionResult StoreAccHead(AccMaster accmaster, string grp_name, int? gID, string AHeadTrace)
        {

            if (gID == 0)
            {
                bool isSuccess = DuplicateGoupNameCK(accmaster.AHead);

                if (isSuccess)
                {
                    return RedirectToAction("myMsgDuplicateAccHead");

                }

                int myID = GetMaxAccId();
                myID = myID + 1;

                //*** This Code is for divide string into two parts and get the value of first part and second part
                var getPrId = grp_name; // get the value from view
                char separator = ':';
                string[] parts = getPrId.Split(separator);
                var myPrId = parts.Length > 0 ? parts[0] : string.Empty;
                var myChGroup = parts.Length > 0 ? parts[1] : string.Empty;
                var myTypeID = parts.Length > 0 ? parts[2] : string.Empty;


                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();

                    string query = @"Insert Into  dbo.AccMasters (Id, AHead, TypeID, PrID, GStatus, ChGroup,ControlAC,CostCenter, AccConfig) 
                                        VALUES(@Id,@AHead,@TypeID,@PrId, @GStatus, @ChGroup, @ControlAC,@CostCenter, @AccConfig)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", myID);
                    cmd.Parameters.AddWithValue("@AHead", accmaster.AHead);
                    cmd.Parameters.AddWithValue("@TypeID", myTypeID);
                    cmd.Parameters.AddWithValue("@PrId", myPrId);
                    cmd.Parameters.AddWithValue("@GStatus", "AH");
                    cmd.Parameters.AddWithValue("@ChGroup", myChGroup);
                    cmd.Parameters.AddWithValue("@ControlAC", accmaster.ControlAC);
                    cmd.Parameters.AddWithValue("@CostCenter", "No");
                    cmd.Parameters.AddWithValue("@AccConfig", accmaster.AccConfig);
                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                return RedirectToAction("MyMsgSaveAccHead");

            }
            else
            {


                //*** This Code is for divide string into two parts and get the value of first part and second part
                var getPrId = grp_name; // get the value from view
                char separator = ':';
                string[] parts = getPrId.Split(separator);
                var myPrId = parts.Length > 0 ? parts[0] : string.Empty;
                var myChGroup = parts.Length > 0 ? parts[1] : string.Empty;
                var myTypeID = parts.Length > 0 ? parts[2] : string.Empty;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"Update dbo.AccMasters set AHead=@AHead, TypeID=@TypeID, PrId=@PrId, ChGroup=@ChGroup, 
                                                ControlAC=@ControlAC, AccConfig=@AccConfig Where Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", gID);
                    cmd.Parameters.AddWithValue("@AHead", accmaster.AHead);
                    cmd.Parameters.AddWithValue("@TypeID", myTypeID);
                    cmd.Parameters.AddWithValue("@PrId", myPrId);
                    cmd.Parameters.AddWithValue("@ChGroup", myChGroup);
                    cmd.Parameters.AddWithValue("@ControlAC", accmaster.ControlAC);
                    cmd.Parameters.AddWithValue("@AccConfig", accmaster.AccConfig);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                //***** Update the type of all the Accounts Head in AccDetails Table *********


                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT AHead  FROM  dbo.AccDetails WHERE  (AHead = @AHead)";
                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@AHead", AHeadTrace);
                    sqlDa.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                        {
                            con1.Open();
                            string query1 = "Update dbo.AccDetails set  AHead=@AHead Where AHead=@AHeadTrace";
                            SqlCommand cmd1 = new SqlCommand(query1, con1);

                            cmd1.Parameters.AddWithValue("@AHeadTrace", AHeadTrace);
                            cmd1.Parameters.AddWithValue("@AHead", accmaster.AHead);

                            cmd1.ExecuteNonQuery();
                            con1.Close();

                        }

                    }

                    con.Close();
                }


                return RedirectToAction("MyMsgUpdateAccHead");

            }

        }

        public List<AccGroup> GetAccHeadForEdit(int Id)
        {
            List<AccGroup> ListOfAccHead = new List<AccGroup>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand(@"SELECT     dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.TypeID, dbo.AccType.TypeHead, dbo.AccMasters.ChGroup, dbo.AccMasters.ControlAC, dbo.AccMasters.AccConfig
                                                    FROM         dbo.AccMasters INNER JOIN
                                                                          dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
                                                    WHERE     (dbo.AccMasters.Id = @Id)", con);
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.AddWithValue("@Id", Id);
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    AccGroup MyAccHead = new AccGroup();

                    MyAccHead.Id = Convert.ToInt32(rdr["Id"]);
                    MyAccHead.AHead = rdr["AHead"].ToString();
                    MyAccHead.TypeId = Convert.ToInt32(rdr["TypeId"]);
                    MyAccHead.TypeHead = rdr["TypeHead"].ToString();
                    MyAccHead.ChGroup = rdr["ChGroup"].ToString();
                    MyAccHead.ControlAC = rdr["ControlAC"].ToString();
                    MyAccHead.AccConfig = rdr["AccConfig"].ToString();

                    ListOfAccHead.Add(MyAccHead);
                }
                con.Close();

            }

            return ListOfAccHead;
        }


        public IActionResult myMsgDuplicateAccHead()
        {
            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData


            };

            ViewData["Msg"] = string.Format("Duplicate accounts head/group can not save!");

            return View("AccHead", AccModelList);
        }

        public IActionResult myMsgSaveAccHead()
        {

            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();
            var myAccConfig = GetAllAccConfig();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData,
                myAccConfig = myAccConfig

            };


            ViewData["Msg"] = string.Format("Accouts head created successfully!");

            return View("AccHead", AccModelList);
        }

        public IActionResult myMsgUpdateAccHead()

        {
            var myType = GetAllAccType();
            var myMaster = GetAllAccMaster();
            var treeData = GetTreeData();
            var myAccConfig = GetAllAccConfig();

            MultipleAccViewModel AccModelList = new MultipleAccViewModel()
            {
                myAccLTypeList = myType,
                myAccMasterList = myMaster,
                myTreeNode = treeData,
                myAccConfig = myAccConfig


            };

            ViewData["Msg"] = string.Format("Accouts head updated successfully!");

            return View("AccHead", AccModelList);
        }


        //*****************************************//
        //*** 4- Accounts Head List Create *******//
        //*****************************************//

        [HttpGet("Accounts/AccHeadList")]
		public IActionResult AccHeadList()
		{
			var myAHead = GetAllAccHead();

			return View(myAHead);
		}



		public List<AccGroup> GetAllAccHead()
		{
			List<AccGroup> ListOfAccHead = new List<AccGroup>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.AccMasters.Id, dbo.AccMasters.AHead, dbo.AccMasters.ChGroup, dbo.AccType.TypeHead,
                                                    dbo.AccMasters.ControlAC, dbo.AccMasters.AccConfig
                                                    FROM         dbo.AccMasters INNER JOIN
                                                                          dbo.AccType ON dbo.AccMasters.TypeID = dbo.AccType.TypeID
                                                    WHERE     (dbo.AccMasters.GStatus = N'AH')
                                                    ORDER BY dbo.AccMasters.Id", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					AccGroup MyAccGroup = new AccGroup();

					MyAccGroup.Id = Convert.ToInt32(rdr["Id"]);
					MyAccGroup.AHead = rdr["AHead"].ToString();
					MyAccGroup.ChGroup = rdr["ChGroup"].ToString();
					MyAccGroup.TypeHead = rdr["TypeHead"].ToString();
					MyAccGroup.ControlAC = rdr["ControlAC"].ToString();
					MyAccGroup.AccConfig = rdr["AccConfig"].ToString();

					ListOfAccHead.Add(MyAccGroup);
				}
				con.Close();

			}

			return ListOfAccHead;
		}


		[HttpPost("Accounts/AccHeadList")]
		public IActionResult DeleteAccHead(int? Id)
		{

			if (Id != 0)
			{
				// **** Checking any data lying under the Head in Accdetails Table****
				DataTable dt = new DataTable();
				using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
				{
					con.Open();
					string query = @"SELECT     dbo.AccMasters.Id, dbo.AccMasters.AHead
                                    FROM         dbo.AccMasters INNER JOIN
                                                          dbo.AccDetails ON dbo.AccMasters.AHead = dbo.AccDetails.AHead
                                    WHERE     (dbo.AccMasters.Id = @Id)";
					SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
					sqlDa.SelectCommand.Parameters.AddWithValue("@Id", Id);
					sqlDa.Fill(dt);

					if (dt.Rows.Count > 0)
					{
						ViewData["Msg"] = string.Format("Data found under the head can not delete!");

					}
					else
					{
						using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
						{
							con1.Open();
							string query1 = "delete from AccMasters  where Id = @Id";
							SqlCommand cmd1 = new SqlCommand(query1, con1);

							cmd1.Parameters.AddWithValue("@Id", Id);

							cmd1.ExecuteNonQuery();
							con1.Close();

						}

						ViewData["Msg"] = string.Format("Accounts head deleted successfully!");
					}

					con.Close();
				}




			}


			//This Next Step is for Reload the Data Again as same View is using for Delete & Listing

			var myHead = GetAllAccHead();


			return View("AccHeadList", myHead);

		}


















	}
}
