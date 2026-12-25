using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Data;
using WebHAPSAcc01.Models;

namespace WebSacollex.Pages.Service
{
    public class RepInventoryFilterServiceModel : PageModel
    {
        private readonly IConfiguration _config;

        public RepInventoryFilterServiceModel(IConfiguration config)
        {
            _config = config;
        }

        private SqlConnection CreateConnection()
        {
            var connectionString = _config.GetConnectionString("MyConnectionSting")
                ?? throw new InvalidOperationException("Connection string 'MyConnectionString' is missing.");
            return new SqlConnection(connectionString);
        }

        public List<Company> Companies { get; set; } = new();

        public void OnGet()
        {
            Companies = GetCompanyInfo();
            Product = GetProducts();
        }

        public class Company
        {
            public string ComName { get; set; } = string.Empty;

            [Required]
            public string Address1 { get; set; } = string.Empty;

            public string Address2 { get; set; } = string.Empty;

            public DateTime? OpDate { get; set; }

            public DateTime? ClDate { get; set; }
        }

        public List<Company> GetCompanyInfo()
        {
            var companies = new List<Company>();

            const string sql = """
                SELECT ComName, Address1, Address2, OpDate, ClDate
                FROM dbo.TBLCOM110070000
                """;

            using var con = CreateConnection();
            using var cmd = new SqlCommand(sql, con)
            {
                CommandType = CommandType.Text
            };

            con.Open();
            using var rdr = cmd.ExecuteReader();

            int ordComName = rdr.GetOrdinal("ComName");
            int ordAddress1 = rdr.GetOrdinal("Address1");
            int ordAddress2 = rdr.GetOrdinal("Address2");
            int ordOpDate = rdr.GetOrdinal("OpDate");
            int ordClDate = rdr.GetOrdinal("ClDate");

            while (rdr.Read())
            {
                companies.Add(new Company
                {
                    ComName = rdr.IsDBNull(ordComName) ? string.Empty : rdr.GetString(ordComName),
                    Address1 = rdr.IsDBNull(ordAddress1) ? string.Empty : rdr.GetString(ordAddress1),
                    Address2 = rdr.IsDBNull(ordAddress2) ? string.Empty : rdr.GetString(ordAddress2),
                    OpDate = rdr.IsDBNull(ordOpDate) ? null : rdr.GetDateTime(ordOpDate),
                    ClDate = rdr.IsDBNull(ordClDate) ? null : rdr.GetDateTime(ordClDate)
                });
            }

            return companies;
        }

        public List<ProductModel> Product { get; set; } = new();
        public class ProductModel
        {
            public int Bus_ID { get; set; }

            public String ProductName { get; set; }

            public String InvType { get; set; }


        }

        private List<ProductModel> GetProducts()
        {
            var list = new List<ProductModel>();
            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT     TOP (100) PERCENT dbo.TBLSTCPRODUCTS.Bus_ID, dbo.TBLSTCPRODUCTS.ProductName, dbo.TBLSTC7000253766.Bus_Name
                                FROM         dbo.TBLSTCPRODUCTS INNER JOIN
                                                      dbo.TBLSTC7000253766 ON dbo.TBLSTCPRODUCTS.Bus_ID = dbo.TBLSTC7000253766.Bus_ID
                                WHERE     (dbo.TBLSTC7000253766.Bus_Name = N'Service Center')
                                ORDER BY dbo.TBLSTCPRODUCTS.ProductName", conn))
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




    }
}