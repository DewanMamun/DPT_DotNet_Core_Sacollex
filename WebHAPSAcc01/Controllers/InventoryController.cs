using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Runtime.Intrinsics.Arm;
using WebHAPSAcc01.Models;

namespace WebHAPSAcc01.Controllers
{
    public class InventoryController : Controller
    {




        private readonly ILogger<InventoryController> _logger;
        private readonly IConfiguration _configuration;


        public InventoryController(ILogger<InventoryController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }


		//**************************************//
		//******* 1- Inventory Group Create ****//
		//**************************************//

		[HttpGet("Inventory/InventoryGroup")]
		public IActionResult InventoryGroup(int Id)
        {
            var treeData = GetTreeData();
			var invtGrp = GetAllInvtGroup();
            var invtGrpById = GetInvtGroupByID(Id);

			MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {
               
                myTreeNode = treeData,
                myInvtMaster = invtGrp,
                myInvtGroupByID = invtGrpById,

                
           
            };

            return View(InvtModelList);
        }


		public List<InvtMaster> GetInvtGroupByID(int Id)
		{
			List<InvtMaster> ListOfInvtGroup = new List<InvtMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, ItemName, ChGroup, TypeID
                                                FROM         dbo.InvtMasters
                                                WHERE     (Id = @Id)", con);

				cmd.CommandType = CommandType.Text;
				cmd.Parameters.AddWithValue("@Id", Id);
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					InvtMaster MyInvtGroup = new InvtMaster();

					MyInvtGroup.Id = Convert.ToInt32(rdr["Id"]);
					MyInvtGroup.ItemName = rdr["ItemName"].ToString();
					MyInvtGroup.TypeID = Convert.ToInt32(rdr["TypeID"]);
					MyInvtGroup.ChGroup = rdr["ChGroup"].ToString();


					ListOfInvtGroup.Add(MyInvtGroup);
				}
				con.Close();

			}

			return ListOfInvtGroup;
		}

		public List<InvtMaster> GetTreeData()
        {
            var nodes = new Dictionary<int, InvtMaster>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("SELECT Id, ItemName, PrId, GStatus FROM dbo.InvtMasters ORDER BY Id", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {

                    var node = new InvtMaster
                    {
                        Id = reader.GetInt32(0),
                        ItemName = reader.GetString(1),
                        PrId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                        GStatus = reader.GetString(3)
                    };
                    nodes[node.Id] = node;
                }
                con.Close();


            }

            var rootNodes = new List<InvtMaster>();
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
        public IActionResult StoreInvtGroup(InvtMaster invtmaster, string grp_name, int? gID)
        {

            if (gID == 0)
            {
                bool isSuccess = DuplicateGoupNameCK(invtmaster.ItemName);

                if (isSuccess)
                {
                    return RedirectToAction("myMsgDuplicateInvtGroup");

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

                    string query = "Insert Into  dbo.InvtMasters (Id, ItemName, TypeID, PrID, GStatus, ChGroup) VALUES(@Id,@ItemName,@TypeID,@PrId, @GStatus, @ChGroup)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", myID);
                    cmd.Parameters.AddWithValue("@ItemName", invtmaster.ItemName);
                    cmd.Parameters.AddWithValue("@TypeID", invtmaster.TypeID);
                    if (myPrId == "NULL")
                    {
                        cmd.Parameters.AddWithValue("@PrId", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@PrId", myPrId);
                    }
                    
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
                    string query = "Update dbo.InvtMasters set ItemName=@ItemName, TypeID=@TypeID Where Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", gID);
                    cmd.Parameters.AddWithValue("@ItemName", invtmaster.ItemName);
                    cmd.Parameters.AddWithValue("@TypeID", invtmaster.TypeID);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                //***** Update the type of all the Accounts group and Head *********


                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT  Id, ItemName, PrId, TypeID
                                    FROM         dbo.InvtMasters
                                    WHERE     (PrId = @PrId)";
                    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                    sqlDa.SelectCommand.Parameters.AddWithValue("@PrId", gID);
                    sqlDa.Fill(dt);

                    if (dt.Rows.Count > 0)
                    {
                        using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                        {
                            con1.Open();
                            string query1 = "Update dbo.InvtMasters set  TypeID=@TypeID Where PrId=@PrId";
                            SqlCommand cmd1 = new SqlCommand(query1, con1);

                            cmd1.Parameters.AddWithValue("@PrId", gID);
                            cmd1.Parameters.AddWithValue("@TypeID", invtmaster.TypeID);

                            cmd1.ExecuteNonQuery();
                            con1.Close();

                        }

                    }

                    con.Close();
                }


                return RedirectToAction("MyMsgUpdate");

            }

        }


        public IActionResult myMsgSave()
        {


            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();

            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,



            };


            ViewData["Msg"] = string.Format("Invetory group created successfully!");

            return View("InventoryGroup", InvtModelList);
        }



        public IActionResult myMsgUpdate()

        {

            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();

            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,



            };


            ViewData["Msg"] = string.Format("Invetory group updated successfully!");

            return View("InventoryGroup", InvtModelList);


        }

        public IActionResult myMsgDuplicateInvtGroup()
        {
            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();

            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,



            };

            ViewData["Msg"] = string.Format("Duplicate inventory group/head can not save!");

            return View("inventoryGroup", InvtModelList);
        }



        private int GetMaxAccId()
        {
            int invtID = 0;


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                using (SqlCommand command = new SqlCommand("SELECT MAX(Id) AS Id  FROM dbo.InvtMasters", con))
                {
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (! reader.IsDBNull("Id"))
                        {
                            invtID = reader.GetInt32(0);
                        }
                            
                        //patient.Code = reader.GetString(1);
                    }

                }

                con.Close();

            }

            return invtID;
        }

        private bool DuplicateGoupNameCK(string? ItemName)
        {
            bool success = false;

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "Select ItemName From dbo.InvtMasters Where ItemName = @ItemName";
                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@ItemName", ItemName);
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
        //****** 2- Inventory Group List ********//
        //**************************************//


        [HttpGet("Inventory/InventoryGroupList")]
		public IActionResult InventoryGroupList()
		{
			var invtGrp = GetAllInvtGroup();

			return View(invtGrp);
		}



		public List<InvtMaster> GetAllInvtGroup()
		{
			List<InvtMaster> ListOfInvtMaster = new List<InvtMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Id, ItemName, ChGroup, TypeID
                                                    FROM         dbo.InvtMasters
                                                    WHERE     (GStatus = N'GR') ORDER BY Id", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					InvtMaster MyInvtMaster = new InvtMaster();

					MyInvtMaster.Id = Convert.ToInt32(rdr["Id"]);
					MyInvtMaster.ItemName = rdr["ItemName"].ToString();
					MyInvtMaster.ChGroup = rdr["ChGroup"].ToString();
					MyInvtMaster.TypeID = Convert.ToInt32(rdr["TypeId"]);

					ListOfInvtMaster.Add(MyInvtMaster);
				}
				con.Close();

			}

			return ListOfInvtMaster;
		}



        [HttpPost("Inventory/InventoryGroupList")]
        public IActionResult DeleteInvtGroup(int? Id)
        {

            if (Id != 0)
            {
                // **** Checking any data lying under the group****
                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT  Id, ItemName, PrId, TypeID
                                    FROM         dbo.InvtMasters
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
                            string query1 = "delete from InvtMasters  where Id = @Id";
                            SqlCommand cmd1 = new SqlCommand(query1, con1);

                            cmd1.Parameters.AddWithValue("@Id", Id);

                            cmd1.ExecuteNonQuery();
                            con1.Close();

                        }

                        ViewData["Msg"] = string.Format("Inventory group deleted successfully!");
                    }

                    con.Close();
                }




            }


            //This Next Step is for Reload the Data Again as same View is using for Delete & Listing

            var invtGrp = GetAllInvtGroup();


            return View("InventoryGroupList", invtGrp);

        }




        //**************************************//
        //******* 3- Inventory Item Create ****//
        //**************************************//

        [HttpGet("Inventory/InventoryItem")]
        public IActionResult InventoryItem(int Id)
        {
            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();
            var invtGrpById = GetInvtItemByID(Id);

            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,
                myInvtGroupByID = invtGrpById,



            };

            return View(InvtModelList);
        }

		public List<InvtMaster> GetInvtItemByID(int Id)
		{
			List<InvtMaster> ListOfInvtGroup = new List<InvtMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     Id, ItemCode, ItemName, PrID, GStatus, TypeID, ChGroup, Unit, ItemDes, BinNo, MinLevel, MaxLevel, ROLevel, SDPer, AITper, VATPer, BarCode
                                                FROM         dbo.InvtMasters
                                                WHERE     (Id = @Id)", con);

				cmd.CommandType = CommandType.Text;
				cmd.Parameters.AddWithValue("@Id", Id);
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					InvtMaster MyInvtItem= new InvtMaster();

					MyInvtItem.Id = Convert.ToInt32(rdr["Id"]);
					MyInvtItem.ItemCode = rdr["ItemCode"].ToString();
					MyInvtItem.ItemName = rdr["ItemName"].ToString();
					MyInvtItem.TypeID = Convert.ToInt32(rdr["TypeID"]);
					MyInvtItem.ChGroup = rdr["ChGroup"].ToString();
                    MyInvtItem.Unit = rdr["Unit"].ToString();
                    MyInvtItem.ItemDes = rdr["ItemDes"].ToString();
                    MyInvtItem.BinNo = rdr["BinNo"].ToString();
                    MyInvtItem.MinLevel = Convert.ToInt32(rdr["MinLevel"]);
                    MyInvtItem.MaxLevel = Convert.ToInt32(rdr["MaxLevel"]);
                    MyInvtItem.ROLevel = Convert.ToInt32(rdr["ROLevel"]);
                    MyInvtItem.AITper = Convert.ToInt32(rdr["AITper"]);
                    MyInvtItem.VATPer = Convert.ToInt32(rdr["VATPer"]);

                    ListOfInvtGroup.Add(MyInvtItem);
				}
				con.Close();

			}

			return ListOfInvtGroup;
		}


		[HttpPost]
        public IActionResult StoreInvtItem(InvtMaster invtmaster, string grp_name, int? gID)
        {

            //*** This Code is for divide string into two parts and get the value of first part and second part
            var getPrId = grp_name; // get the value from view
            char separator = ':';
            string[] parts = getPrId.Split(separator);
            var myPrId = parts.Length > 0 ? parts[0] : string.Empty;
            var myChGroup = parts.Length > 0 ? parts[1] : string.Empty;
            var myTypeID = parts.Length > 0 ? parts[2] : string.Empty;


            if (gID == 0)
            {
                bool isSuccess1 = DuplicateItemCodeCK(invtmaster.ItemCode);

                if (isSuccess1)
                {
                    return RedirectToAction("myMsgDuplicateInvtCode");

                }

                bool isSuccess2 = DuplicateGoupNameCK(invtmaster.ItemName);

                if (isSuccess2)
                {
                    return RedirectToAction("myMsgDuplicateInvtItem");

                }

                int myID = GetMaxAccId();
                myID = myID + 1;

            

                //ViewData["Ck"] = myPrId;

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();

                    string query = @"Insert Into  dbo.InvtMasters (Id, ItemCode, ItemName, TypeID, PrID,  GStatus, ChGroup, Unit,ItemDes,BinNo, MinLevel, MaxLevel, ROLevel, AITPer, VATPer) 
                                                    VALUES(@Id, @ItemCode, @ItemName,@TypeID,@PrId, @GStatus, @ChGroup, @Unit, @ItemDes, @BinNo, @MinLevel, @MaxLevel, @ROLevel, @AITPer, @VATPer)";

                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", myID);
                    cmd.Parameters.AddWithValue("@ItemCode", invtmaster.ItemCode);
                    cmd.Parameters.AddWithValue("@ItemName", invtmaster.ItemName);
                    cmd.Parameters.AddWithValue("@TypeID", myTypeID);
                    cmd.Parameters.AddWithValue("@PrId", myPrId);
                    cmd.Parameters.AddWithValue("@GStatus", "AH");
                    cmd.Parameters.AddWithValue("@ChGroup", myChGroup);
                    cmd.Parameters.AddWithValue("@Unit", invtmaster.Unit);

                    if (invtmaster.ItemDes == null)
                    {
                        cmd.Parameters.AddWithValue("@ItemDes", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@ItemDes", invtmaster.ItemDes);
                    }

                    if (invtmaster.BinNo == null)
                    {
                        cmd.Parameters.AddWithValue("@BinNo", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BinNo", invtmaster.BinNo);
                    }
                    cmd.Parameters.AddWithValue("@MinLevel", invtmaster.MinLevel);
                    cmd.Parameters.AddWithValue("@MaxLevel", invtmaster.MaxLevel);
                    cmd.Parameters.AddWithValue("@ROLevel", invtmaster.ROLevel);
                    cmd.Parameters.AddWithValue("@AITPer", invtmaster.AITper);
                    cmd.Parameters.AddWithValue("@VATPer", invtmaster.VATPer);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                return RedirectToAction("MyMsgSaveItem");

            }
            else
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"Update dbo.InvtMasters set ItemCode=@ItemCode,ItemName=@ItemName, TypeID=@TypeID, PrID=@PrId, GStatus=@GStatus, 
                                     ChGroup=@ChGroup, Unit=@Unit, ItemDes=@ItemDes, BinNo=@BinNo, MinLevel=@MinLevel,
                                     MaxLevel=@MaxLevel, ROLevel=@ROLevel, AITPer=@AITPer, VATPer=@VATPer  Where Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@Id", gID);
                    cmd.Parameters.AddWithValue("@ItemCode", invtmaster.ItemCode);
                    cmd.Parameters.AddWithValue("@ItemName", invtmaster.ItemName);
                    cmd.Parameters.AddWithValue("@TypeID", myTypeID);
                    cmd.Parameters.AddWithValue("@PrId", myPrId);
                    cmd.Parameters.AddWithValue("@GStatus", "AH");
                    cmd.Parameters.AddWithValue("@ChGroup", myChGroup);
                    cmd.Parameters.AddWithValue("@Unit", invtmaster.Unit);

                    if (invtmaster.ItemDes == null)
                    {
                        cmd.Parameters.AddWithValue("@ItemDes", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@ItemDes", invtmaster.ItemDes);
                    }

                    if (invtmaster.BinNo == null)
                    {
                        cmd.Parameters.AddWithValue("@BinNo", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@BinNo", invtmaster.BinNo);
                    }
                    cmd.Parameters.AddWithValue("@MinLevel", invtmaster.MinLevel);
                    cmd.Parameters.AddWithValue("@MaxLevel", invtmaster.MaxLevel);
                    cmd.Parameters.AddWithValue("@ROLevel", invtmaster.ROLevel);
                    cmd.Parameters.AddWithValue("@AITPer", invtmaster.AITper);
                    cmd.Parameters.AddWithValue("@VATPer", invtmaster.VATPer);

                    cmd.ExecuteNonQuery();
                    con.Close();

                }

                //***** Update the type of all the Accounts group and Head *********


                //DataTable dt = new DataTable();
                //using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                //{
                //    con.Open();
                //    string query = @"SELECT  Id, ItemName, PrId, TypeID
                //                    FROM         dbo.InvtMasters
                //                    WHERE     (PrId = @PrId)";
                //    SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                //    sqlDa.SelectCommand.Parameters.AddWithValue("@PrId", gID);
                //    sqlDa.Fill(dt);

                //    if (dt.Rows.Count > 0)
                //    {
                //        using (SqlConnection con1 = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                //        {
                //            con1.Open();
                //            string query1 = "Update dbo.InvtMasters set  TypeID=@TypeID Where PrId=@PrId";
                //            SqlCommand cmd1 = new SqlCommand(query1, con1);

                //            cmd1.Parameters.AddWithValue("@PrId", gID);
                //            cmd1.Parameters.AddWithValue("@TypeID", invtmaster.TypeID);

                //            cmd1.ExecuteNonQuery();
                //            con1.Close();

                //        }

                //    }

                //    con.Close();
                //}


                return RedirectToAction("MyMsgUpdateItem");

            }

        }


        public IActionResult myMsgSaveItem()
        {


            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();
            

            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,
             



            };


            ViewData["Msg"] = string.Format("Save");

            return View("InventoryItem", InvtModelList);
        }

        public IActionResult myMsgUpdateItem()
        {


            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();


            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,




            };


            ViewData["Msg"] = string.Format("Update");

            return View("InventoryItem", InvtModelList);
        }


        public IActionResult myMsgDuplicateInvtCode()
        {
            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();


            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,


            };


            ViewData["Msg"] = string.Format("Duplicate");

            return View("inventoryItem", InvtModelList);
        }

        public IActionResult myMsgDuplicateInvtItem()
        {
            var treeData = GetTreeData();
            var invtGrp = GetAllInvtGroup();


            MultipleInvtViewModel InvtModelList = new MultipleInvtViewModel()
            {

                myTreeNode = treeData,
                myInvtMaster = invtGrp,




            };


            ViewData["Msg"] = string.Format("Duplicate inventory item name can not save!");

            return View("inventoryItem", InvtModelList);
        }

        private bool DuplicateItemCodeCK(string? ItemCode)
        {
            bool success = false;

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "SELECT ItemCode  FROM dbo.InvtMasters  WHERE (ItemCode = @ItemCode)";

                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@ItemCode", ItemCode);
                sqlDa.Fill(dt);

                if (dt.Rows.Count == 1)
                {
                    success = true;
                }

                con.Close();
            }

            return success;
        }

        [HttpGet]
        public JsonResult CheckItemCode(string ItemCode)
        {
            bool isAvailable = DuplicateItemCodeCK(ItemCode);

            return Json(new { isAvailable });

        }


        private bool DuplicateItemNameCK(string? ItemName)
        {
            bool success = false;

            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                con.Open();

                string query = "Select ItemName From dbo.InvtMasters Where ItemName = @ItemName";
                SqlDataAdapter sqlDa = new SqlDataAdapter(query, con);
                sqlDa.SelectCommand.Parameters.AddWithValue("@ItemName", ItemName);
                sqlDa.Fill(dt);

                if (dt.Rows.Count == 1)
                {
                    success = true;
                }

                con.Close();
            }

            return success;
        }

     
        [HttpGet]
        public JsonResult CheckItemName(string ItemName)
        {
            bool isAvailable = DuplicateItemNameCK(ItemName);

            return Json(new { isAvailable });

        }


        //**************************************//
        //****** 4- Inventory Item List ********//
        //**************************************//


        [HttpGet("Inventory/InventoryItemList")]
		public IActionResult InventoryItemList()
		{
			var invtItem = GetAllInvtItem();

			return View(invtItem);
		}



		public List<InvtMaster> GetAllInvtItem()
		{
			List<InvtMaster> ListOfInvtMaster = new List<InvtMaster>();


			using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
			{
				SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT Id, ItemCode, ItemName, Unit, ChGroup, ItemDes
                                                FROM         dbo.InvtMasters
                                                WHERE     (GStatus = N'AH')
                                                ORDER BY Id", con);
				cmd.CommandType = CommandType.Text;
				con.Open();
				SqlDataReader rdr = cmd.ExecuteReader();

				while (rdr.Read())
				{

					InvtMaster MyInvtMaster = new InvtMaster();

					MyInvtMaster.Id = Convert.ToInt32(rdr["Id"]);
					MyInvtMaster.ItemCode = rdr["ItemCode"].ToString();
					MyInvtMaster.ItemName = rdr["ItemName"].ToString();
					MyInvtMaster.Unit = rdr["Unit"].ToString();
					MyInvtMaster.ChGroup = rdr["ChGroup"].ToString();
					MyInvtMaster.ItemDes = rdr["ItemDes"].ToString();

					ListOfInvtMaster.Add(MyInvtMaster);
				}
				con.Close();

			}

			return ListOfInvtMaster;
		}







        [HttpPost("Inventory/InventoryItemList")]
        public IActionResult DeleteInvItem(int? Id)
        {

            if (Id != 0)
            {
                // **** Checking any data lying under the group****
                DataTable dt = new DataTable();
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    con.Open();
                    string query = @"SELECT  Id, ItemName, PrId, TypeID
                                    FROM         dbo.InvtMasters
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
                            string query1 = "delete from InvtMasters  where Id = @Id";
                            SqlCommand cmd1 = new SqlCommand(query1, con1);

                            cmd1.Parameters.AddWithValue("@Id", Id);

                            cmd1.ExecuteNonQuery();
                            con1.Close();

                        }

                        ViewData["Msg"] = string.Format("Delete");
                    }

                    con.Close();
                }




            }


			//This Next Step is for Reload the Data Again as same View is using for Delete & Listing

			var invtItem = GetAllInvtItem();


			return View("InventoryItemList", invtItem);

        }



      


    }
}
