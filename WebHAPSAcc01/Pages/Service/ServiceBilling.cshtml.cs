using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace WebSacollex.Pages.Service
{
    public class ServiceBillingModel : PageModel
    {
        private readonly IConfiguration _config;

        public ServiceBillingModel(IConfiguration config) => _config = config;

        private SqlConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting")
                ?? throw new InvalidOperationException("Connection string 'MyConnectionSting' not found."));

        [BindProperty(SupportsGet = true)] public string BillRef { get; set; } = string.Empty;
        [BindProperty(SupportsGet = true)] public string CustomerName { get; set; } = string.Empty;
        [BindProperty(SupportsGet = true)] public string Mobile { get; set; } = string.Empty;

        public List<JobCardSparePartDto> SparePartsList { get; set; } = new();
        public decimal TotalSparesAmount { get; set; }

        [BindProperty(SupportsGet = true)] public decimal PartsCharge { get; set; }
        public decimal InstallationCharge { get; set; }
        public decimal OpeningCharge { get; set; }
        public decimal FittingCharge { get; set; }
        public decimal ServiceCharge { get; set; } = 500m;
        public decimal TakenAmount { get; set; }
        public string? BillBrand { get; set; }
        public string? CapacityRange { get; set; }
        public string? CourierIdentificationDelv { get; set; }
        public string WarrantyStatus { get; set; } = "No";
        public string JobStatus { get; set; } = "Open";
        public string InstallationRatesJson { get; private set; } = "[]";

        public List<AccountHeadDto> jobSparesSalesAccList { get; set; } = new();
        public List<AccountHeadDto> jobWorkshopDisAccList { get; set; } = new();
        public List<AccountHeadDto> jobWorkshopVATAccList { get; set; } = new();
        public List<AccountHeadDto> jobWorkshopCashBankAccList { get; set; } = new();
        public List<AccountHeadDto> jobWarrantyExpAccList { get; set; } = new();
        public List<AccountHeadDto> jobWorkshopSalesLabourAccList { get; set; } = new();
        public List<AccountHeadDto> jobWorkshopCardChargesAccList { get; set; } = new();

        public class AccountHeadDto { public string AHead { get; set; } = string.Empty; }

        public class JobCardSparePartDto
        {
            public int JobCardSparePartID { get; set; }
            public string JobNo { get; set; } = string.Empty;
            public string PartsCode { get; set; } = string.Empty;
            public string UsedSpareParts { get; set; } = string.Empty;
            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Discount { get; set; }
            public decimal LineTotal { get; set; }
            public decimal VAT { get; set; }
            public decimal InvoiceTotal { get; set; }
            public string Remarks { get; set; } = string.Empty;
        }

        public class UpdateJobCardBillRequest
        {
            public string JobNo { get; set; } = string.Empty;
            public decimal PartsCharge { get; set; }
            public decimal InstallationCharge { get; set; }
            public decimal OpeningCharge { get; set; }
            public decimal FittingCharge { get; set; }
            public decimal ServiceCharge { get; set; }
            public decimal TakenAmount { get; set; }
            public string? BillBrand { get; set; }
            public string? CapacityRange { get; set; }
            public string? CourierIdentificationDelv { get; set; }
            public string? WarrantyStatus { get; set; }
            public string? JobStatus { get; set; }
        }

        public async Task OnGetAsync(string? billRef, string? customerName, string? mobile)
        {
            ViewData["User"] = HttpContext.Session.GetString("Username");

            BillRef = (billRef ?? BillRef ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(customerName)) CustomerName = customerName;
            if (!string.IsNullOrWhiteSpace(mobile)) Mobile = mobile;

            if (!string.IsNullOrWhiteSpace(BillRef))
                await LoadSparePartsAsync(BillRef);

            jobSparesSalesAccList = await LoadAccountsAsync("Job Sales A/C");
            jobWorkshopDisAccList = await LoadAccountsAsync("Job Discount A/C");
            jobWorkshopVATAccList = await LoadAccountsAsync("VAT A/C-Purchases/Sales Invoice");
            jobWorkshopCashBankAccList = await LoadAccountsAsync("Job Cash Bank A/C");
            jobWarrantyExpAccList = await LoadAccountsAsync("Job Warranty Expenses A/C");
            jobWorkshopSalesLabourAccList = await LoadAccountsAsync("Job Sales Labour A/C");
            jobWorkshopCardChargesAccList = await LoadAccountsAsync("Job Card Charges A/C");

            await LoadJobCardBillingAsync(BillRef);
            await LoadInstallationRatesAsync();
        }

        private async Task<List<AccountHeadDto>> LoadAccountsAsync(string accConfig)
        {
            var list = new List<AccountHeadDto>();
            const string sql = "SELECT AHead FROM dbo.TBLACC110050500 WHERE GStatus = 'AH' AND AccConfig = @AccConfig";

            await using var conn = CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@AccConfig", SqlDbType.VarChar, 100).Value = accConfig;

            await conn.OpenAsync();
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AccountHeadDto { AHead = rdr.IsDBNull(0) ? string.Empty : rdr.GetString(0) });

            return list;
        }

        private async Task LoadSparePartsAsync(string jobNo)
        {
            const string sql = @"
                SELECT JobCardSparePartID, JobNo, PartsCode, UsedSpareParts, Quantity, UnitPrice, Discount, LineTotal, VAT, InvoiceTotal, Remarks
                FROM dbo.JobCardSparePart
                WHERE RTRIM(LTRIM(JobNo)) = @JobNo
                ORDER BY JobCardSparePartID ASC;";

            await using var conn = CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNo;

            await conn.OpenAsync();
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var item = new JobCardSparePartDto
                {
                    JobCardSparePartID = rdr.GetInt32(0),
                    JobNo = rdr["JobNo"]?.ToString() ?? "",
                    PartsCode = rdr["PartsCode"]?.ToString() ?? "",
                    UsedSpareParts = rdr["UsedSpareParts"]?.ToString() ?? "",
                    Quantity = rdr["Quantity"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["Quantity"]),
                    UnitPrice = rdr["UnitPrice"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["UnitPrice"]),
                    Discount = rdr["Discount"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["Discount"]),
                    LineTotal = rdr["LineTotal"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["LineTotal"]),
                    VAT = rdr["VAT"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["VAT"]),
                    InvoiceTotal = rdr["InvoiceTotal"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["InvoiceTotal"]),
                    Remarks = rdr["Remarks"]?.ToString() ?? ""
                };
                SparePartsList.Add(item);
                TotalSparesAmount += item.LineTotal;
            }
        }

        private async Task LoadJobCardBillingAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo)) { PartsCharge = TotalSparesAmount; return; }

            const string sql = @"
                SELECT PartsCharge, InstallationCharge, OpeningCharge, FittingCharge,
                       ServiceCharge, TakenAmount, BillBrand, CapacityRange,
                       CourierIdentificationDelv, WarrantyStatus, JobStatus
                FROM dbo.JobCard
                WHERE JobNo = @JobNo;";

            await using var conn = CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = jobNo;

            await conn.OpenAsync();
            await using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
            {
                decimal dbPartsCharge = rdr["PartsCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["PartsCharge"]);
                PartsCharge = SparePartsList.Count > 0 ? TotalSparesAmount : dbPartsCharge;
                InstallationCharge = rdr["InstallationCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["InstallationCharge"]);
                OpeningCharge = rdr["OpeningCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["OpeningCharge"]);
                FittingCharge = rdr["FittingCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["FittingCharge"]);
                ServiceCharge = rdr["ServiceCharge"] == DBNull.Value ? 500m : Convert.ToDecimal(rdr["ServiceCharge"]);
                TakenAmount = rdr["TakenAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["TakenAmount"]);
                BillBrand = rdr["BillBrand"] == DBNull.Value ? null : rdr["BillBrand"].ToString()?.Trim();
                CapacityRange = rdr["CapacityRange"] == DBNull.Value ? null : rdr["CapacityRange"].ToString()?.Trim();
                CourierIdentificationDelv = rdr["CourierIdentificationDelv"] == DBNull.Value ? null : rdr["CourierIdentificationDelv"].ToString()?.Trim();
                WarrantyStatus = rdr["WarrantyStatus"] == DBNull.Value ? "No" : (rdr["WarrantyStatus"].ToString()?.Trim() ?? "No");
                JobStatus = rdr["JobStatus"] == DBNull.Value ? "Open" : (rdr["JobStatus"].ToString()?.Trim() ?? "Open");
            }
            else
            {
                PartsCharge = TotalSparesAmount;
            }
        }

        private async Task LoadInstallationRatesAsync()
        {
            var rates = new List<object>();
            const string sql = @"
                SELECT SL, Product, Brand, CapacityRange, InstallationCharge, OpeningCharge, FittingCharge
                FROM dbo.JobCardInstallationCharge
                ORDER BY ISNULL(SL, 999999), Brand, CapacityRange";

            await using var conn = CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            await conn.OpenAsync();

            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                rates.Add(new
                {
                    sl = rdr["SL"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["SL"]),
                    product = rdr["Product"]?.ToString() ?? "",
                    brand = rdr["Brand"]?.ToString() ?? "",
                    capacity = rdr["CapacityRange"]?.ToString() ?? "",
                    installation = rdr["InstallationCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(rdr["InstallationCharge"]),
                    opening = rdr["OpeningCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(rdr["OpeningCharge"]),
                    fitting = rdr["FittingCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(rdr["FittingCharge"])
                });
            }
            InstallationRatesJson = System.Text.Json.JsonSerializer.Serialize(rates);
        }

        public async Task<IActionResult> OnPostUpdateBillAsync([FromBody] UpdateJobCardBillRequest input)
        {
            if (input is null || string.IsNullOrWhiteSpace(input.JobNo))
                return BadRequest(new { success = false, message = "JobNo is required." });

            string jobStatus = string.Equals(input.JobStatus, "Open", StringComparison.OrdinalIgnoreCase) ? "Open" : "Close";
            string warrantyStatus = string.Equals(input.WarrantyStatus, "Yes", StringComparison.OrdinalIgnoreCase) ? "Yes" : "No";

            const string sql = @"
                UPDATE dbo.JobCard
                SET
                    PartsCharge                 = @PartsCharge,
                    InstallationCharge          = @InstallationCharge,
                    OpeningCharge               = @OpeningCharge,
                    FittingCharge               = @FittingCharge,
                    ServiceCharge               = @ServiceCharge,
                    TakenAmount                 = @TakenAmount,
                    BillBrand                   = @BillBrand,
                    CapacityRange               = @CapacityRange,
                    CourierIdentificationDelv = @CourierIdentificationDelv,
                    WarrantyStatus              = @WarrantyStatus,
                    JobStatus                   = @JobStatus
                WHERE JobNo = @JobNo;";

            try
            {
                await using var conn = CreateConnection();
                await using var cmd = new SqlCommand(sql, conn);

                cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = input.JobNo.Trim();
                cmd.Parameters.Add("@PartsCharge", SqlDbType.Decimal).Value = input.PartsCharge;
                cmd.Parameters.Add("@InstallationCharge", SqlDbType.Decimal).Value = input.InstallationCharge;
                cmd.Parameters.Add("@OpeningCharge", SqlDbType.Decimal).Value = input.OpeningCharge;
                cmd.Parameters.Add("@FittingCharge", SqlDbType.Decimal).Value = input.FittingCharge;
                cmd.Parameters.Add("@ServiceCharge", SqlDbType.Decimal).Value = input.ServiceCharge;
                cmd.Parameters.Add("@TakenAmount", SqlDbType.Decimal).Value = input.TakenAmount;
                cmd.Parameters.Add("@BillBrand", SqlDbType.VarChar, 50).Value =
                    string.IsNullOrWhiteSpace(input.BillBrand) ? DBNull.Value : input.BillBrand.Trim();
                cmd.Parameters.Add("@CapacityRange", SqlDbType.VarChar, 50).Value =
                    string.IsNullOrWhiteSpace(input.CapacityRange) ? DBNull.Value : input.CapacityRange.Trim();
                cmd.Parameters.Add("@CourierIdentificationDelv", SqlDbType.VarChar, 100).Value =
                    string.IsNullOrWhiteSpace(input.CourierIdentificationDelv) ? DBNull.Value : input.CourierIdentificationDelv.Trim();
                cmd.Parameters.Add("@WarrantyStatus", SqlDbType.VarChar, 20).Value = warrantyStatus;
                cmd.Parameters.Add("@JobStatus", SqlDbType.VarChar, 20).Value = jobStatus;

                foreach (SqlParameter p in cmd.Parameters)
                {
                    if (p.SqlDbType == SqlDbType.Decimal) { p.Precision = 18; p.Scale = 2; }
                }

                await conn.OpenAsync();
                int rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new { success = false, message = $"No JobCard found for JobNo '{input.JobNo}'." });

                return new JsonResult(new { success = true, jobStatus, rowsAffected = rows });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Save error: {ex.Message}" });
            }
        }

        public async Task<IActionResult> OnGetCheckSparePartsStatusAsync(string jobNo)
        {
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrWhiteSpace(username))
            {
                return new JsonResult(new { success = false, message = "Session expired." })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                };
            }

            if (string.IsNullOrWhiteSpace(jobNo))
                return new JsonResult(new { hasUnavailable = false });

            const string sql = @"
        SELECT COUNT(1)
        FROM dbo.JobCardSparePart
        WHERE JobNo = @JobNo AND Status = N'Unavailable';";

            await using var conn = CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = jobNo.Trim();

            await conn.OpenAsync();
            int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            return new JsonResult(new { hasUnavailable = count > 0 });
        }







    }
}