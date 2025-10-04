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

            var foundUserName = FindUserName(UserName);

            var taskItems = new List<RepeatTask >();



            if (!string.IsNullOrEmpty(foundUserName))
            {

                var CommonUser = "Sales";

                using (var connection = new SqlConnection(_connectionString))
                {
                    var command = new SqlCommand(@"
                SELECT TDate, ItemName, PrId, GRType, Pages, Controller, UserName
                FROM dbo.RepeatTask
                WHERE UserName = @UserName", connection);

                    command.Parameters.AddWithValue("@UserName", CommonUser);

                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            taskItems.Add(new RepeatTask
                            {
                                TDate = reader.GetDateTime(0),
                                ItemName = reader.GetString(1),
                                PrId = reader.GetInt32(2),
                                GRType = reader.GetString(3),
                                Pages = reader.GetString(4),
                                Controller = reader.GetString(5),
                                UserName = reader.GetString(6) // include if RepeatTask has this property
                            });
                        }
                    }
                }
            }
            else
            {
                var CommonUser = "Admin";

                using (var connection = new SqlConnection(_connectionString))
                {
                    var command = new SqlCommand(@"
                SELECT TDate, ItemName, PrId, GRType, Pages, Controller, UserName
                FROM dbo.RepeatTask
                WHERE UserName = @UserName", connection);

                    command.Parameters.AddWithValue("@UserName", CommonUser);

                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            taskItems.Add(new RepeatTask
                            {
                                TDate = reader.GetDateTime(0),
                                ItemName = reader.GetString(1),
                                PrId = reader.GetInt32(2),
                                GRType = reader.GetString(3),
                                Pages = reader.GetString(4),
                                Controller = reader.GetString(5),
                                UserName = reader.GetString(6) // include if RepeatTask has this property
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


    }
}
