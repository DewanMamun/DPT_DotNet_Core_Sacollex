using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient; // or System.Data.SqlClient
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace WebSacollex.Pages.Service
{
    public class ReportBillingModel : PageModel
    {
        private readonly string _connectionString;

        public ReportBillingModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("MyConnectionSting")
                ?? throw new InvalidOperationException("DefaultConnection is missing.");
        }

        public string JobNo { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;

        public decimal PartsCharge { get; set; }
        public decimal InstallationCharge { get; set; }
        public decimal OpeningCharge { get; set; }
        public decimal FittingCharge { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal TakenAmount { get; set; }

        public Company? CompanyInfo { get; set; }

        public List<SparePartLine> SpareParts { get; set; } = new();

        public decimal TotalSparesAmount => SpareParts.Sum(x => x.LineTotal);

        public decimal DueAmount =>
            (PartsCharge + InstallationCharge + OpeningCharge + FittingCharge + ServiceCharge) - TakenAmount;

        public async Task<IActionResult> OnGetAsync(string? jobNo, string? customerName = null, string? mobile = null)
        {

            CompanyInfo = GetCompanyInfo().FirstOrDefault();

            if (string.IsNullOrWhiteSpace(jobNo))
                return BadRequest("JobNo is required.");

            JobNo = jobNo.Trim();
            CustomerName = customerName ?? string.Empty;
            Mobile = mobile ?? string.Empty;

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            // 1. Spare parts
            const string partsSql = @"
                SELECT JobNo, PartsCode, UsedSpareParts, Quantity, UnitPrice, Discount, LineTotal
                FROM dbo.JobCardSparePart
                WHERE JobNo = @JobNo";

            using (var cmd = new SqlCommand(partsSql, conn))
            {
                cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = JobNo;
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    SpareParts.Add(new SparePartLine
                    {
                        PartsCode = reader["PartsCode"]?.ToString() ?? string.Empty,
                        UsedSpareParts = reader["UsedSpareParts"]?.ToString() ?? string.Empty,
                        Quantity = reader["Quantity"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["Quantity"]),
                        UnitPrice = reader["UnitPrice"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["UnitPrice"]),
                        Discount = reader["Discount"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["Discount"]),
                        LineTotal = reader["LineTotal"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["LineTotal"])
                    });
                }
            }

            // 2. JobCard charges
            const string jobSql = @"
                SELECT JobNo, PartsCharge, InstallationCharge, OpeningCharge, FittingCharge, ServiceCharge, TakenAmount
                FROM dbo.JobCard
                WHERE JobNo = @JobNo";

            using (var cmd = new SqlCommand(jobSql, conn))
            {
                cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = JobNo;
                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    PartsCharge = reader["PartsCharge"] == DBNull.Value ? TotalSparesAmount : Convert.ToDecimal(reader["PartsCharge"]);
                    InstallationCharge = reader["InstallationCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["InstallationCharge"]);
                    OpeningCharge = reader["OpeningCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["OpeningCharge"]);
                    FittingCharge = reader["FittingCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["FittingCharge"]);
                    ServiceCharge = reader["ServiceCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["ServiceCharge"]);
                    TakenAmount = reader["TakenAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["TakenAmount"]);
                }
            }

            return Page();
        }

        public sealed class SparePartLine
        {
            public string PartsCode { get; set; } = string.Empty;
            public string UsedSpareParts { get; set; } = string.Empty;
            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Discount { get; set; }
            public decimal LineTotal { get; set; }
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


            using var con = new SqlConnection(_connectionString);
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



















    }
}