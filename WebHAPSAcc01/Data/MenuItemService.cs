using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebHAPSAcc01.Data
{
    public class MenuItemService
    {


        private readonly string _connectionString;

        public MenuItemService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<MenuItem> GetMenuItems()
        {
            var menuItems = new List<MenuItem>();

            using (var connection = new SqlConnection(_connectionString))
            {
                var command = new SqlCommand("SELECT     Id, ItemName, PrId, GRType, Pages, Controller, UserName  FROM  dbo.MenuItems  WHERE  PrId > 0 Order by Id", connection);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        menuItems.Add(new MenuItem
                        {
                            Id = reader.GetInt32(0),
                            ItemName = reader.GetString(1),
                            PrId = reader.GetInt32(2),
                            GrType = reader.GetString(3),
                            Pages = reader.GetString(4),
                            Controller = reader.GetString(5)
                            
                        });
                    }
                }
            }

            return menuItems;
        }

        public List<Company> GetComapnyInfo()
        {
            List<Company> ListOfComapny = new List<Company>();



            using (var con = new SqlConnection(_connectionString))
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


        public List<RepeatTask> GetRepaetTaskItem( string UserName)
        {

            //var foundUserName = FindUserName(UserName);

            var userLevel = FindUserLevel(UserName);

            var userGroup = FindUserGroup(UserName);

            var taskItems = new List<RepeatTask >();



            if (!string.IsNullOrEmpty(userLevel))
            {

                using (var connection = new SqlConnection(_connectionString))
                {
                    var command = new SqlCommand(@"SELECT  ItemName, PrId, Pages, Controller, UserName, UserLevel
                                                FROM dbo.AppMenus
                                                WHERE UserLevel = @UserLevel AND UserGroup = @UserGroup Order By PrId", connection);

                    command.Parameters.AddWithValue("@UserLevel", userLevel);
                    command.Parameters.AddWithValue("@UserGroup", userGroup);

                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            taskItems.Add(new RepeatTask
                            {
                             
                                ItemName = reader.GetString(0),
                                PrId = reader.GetInt32(1),
                                Pages = reader.GetString(2),
                                Controller = reader.GetString(3),
                                UserName = reader.GetString(4) // include if RepeatTask has this property
                            });
                        }
                    }
                }
            }
            

            return taskItems;
        }

        public List<ApprovalTask> GetApprovalTaskItem(string UserName)
        {

            //var foundUserName = FindUserName(UserName);

            var userLevel = FindUserLevel(UserName);

            var taskItems = new List<ApprovalTask>();



            if (!string.IsNullOrEmpty(userLevel) && UserName == "Admin")
            {

                using (var connection = new SqlConnection(_connectionString))
                {
                    var command = new SqlCommand(@"SELECT     TOP (100) PERCENT CASE WHEN StageName IS NULL THEN Stages ELSE StageName END AS StageName, Stages
                                                FROM         dbo.comDocumentStage
                                                WHERE     (DocumentType = N'Tour Expenses')
                                                ORDER BY Stages", connection);

                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            taskItems.Add(new ApprovalTask
                            {
                                StageName = reader.GetString(0),
                                Stages = reader.GetString(1),

                            });
                        }
                    }
                }
            }
            else if (!string.IsNullOrEmpty(userLevel) && UserName != "Admin")
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var command = new SqlCommand(@"SELECT     TOP (100) PERCENT CASE WHEN dbo.comDocumentStage.StageName IS NULL THEN dbo.comDocumentStage.Stages ELSE dbo.comDocumentStage.StageName END AS StageName, dbo.comDocumentStage.Stages
                                            FROM         dbo.comDocumentStage INNER JOIN
                                                                  dbo.comDocumentGroup ON dbo.comDocumentStage.Stages = dbo.comDocumentGroup.Stage INNER JOIN
                                                                  dbo.TBLCOM110070300 ON dbo.comDocumentGroup.UserID = dbo.TBLCOM110070300.UserID
                                            WHERE     (dbo.comDocumentStage.DocumentType = N'Tour Expenses') AND (dbo.TBLCOM110070300.UserName = @UserName)
                                            ORDER BY dbo.comDocumentStage.Stages", connection);

                    command.Parameters.AddWithValue("@UserName", UserName);

                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            taskItems.Add(new ApprovalTask
                            {
                                StageName = reader.GetString(0),
                                Stages = reader.GetString(1),
                            });
                        }
                    }
                }
            }


            return taskItems;
        }

        public string FindUserName(string myUser)
        {
            string UserName = "";

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"SELECT     UserName, ModuleName, Id, ProductName, SalesPerson
                                FROM         dbo.TBLCOM110070105
                                WHERE     (SalesPerson = @myUser)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@myUser", myUser);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        UserName = Convert.ToString(result);
                    }
                }
            }

            return UserName;
        }


        public string FindUserLevel(string myUser)
        {
            string UserLevel = "";

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"SELECT     UserLevel
                                FROM         dbo.TBLCOM110070300
                                WHERE     (UserName = @myUser)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@myUser", myUser);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        UserLevel = Convert.ToString(result);
                    }
                }
            }

            return UserLevel;
        }

        public string FindUserGroup(string myUser)
        {
            string UserGroup = "";

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"SELECT     UserGroup
                                FROM         dbo.TBLCOM110070300
                                WHERE     (UserName = @myUser)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@myUser", myUser);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        UserGroup = Convert.ToString(result);
                    }
                }
            }

            return UserGroup;
        }





    }
}
