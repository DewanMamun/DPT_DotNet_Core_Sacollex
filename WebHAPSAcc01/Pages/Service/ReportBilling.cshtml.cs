using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient; // or System.Data.SqlClient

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

        public List<SparePartLine> SpareParts { get; set; } = new();

        public decimal TotalSparesAmount => SpareParts.Sum(x => x.LineTotal);

        public decimal DueAmount =>
            (PartsCharge + InstallationCharge + OpeningCharge + FittingCharge + ServiceCharge) - TakenAmount;

        public async Task<IActionResult> OnGetAsync(string? jobNo, string? customerName = null, string? mobile = null)
        {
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
    }
}