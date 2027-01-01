using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient; // Use System.Data.SqlClient if on legacy package
using Microsoft.Extensions.Configuration;

namespace WebSacollex.Pages.Service
{
    public class ServiceBillingModel : PageModel
    {
        private readonly IConfiguration _config;

        public ServiceBillingModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [BindProperty(SupportsGet = true)]
        public string BillRef { get; set; }

        [BindProperty(SupportsGet = true)]
        public string CustomerName { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Mobile { get; set; }

        public List<JobCardSparePartDto> SparePartsList { get; set; } = new List<JobCardSparePartDto>();
        public decimal TotalSparesAmount { get; set; } = 0m;


        [BindProperty(SupportsGet = true)]
        public decimal PartsCharge { get; set; }
        public decimal InstallationCharge { get; set; }
        public decimal OpeningCharge { get; set; }
        public decimal FittingCharge { get; set; }
        public decimal ServiceCharge { get; set; } = 500m;
        public decimal TakenAmount { get; set; }
        public string? BillBrand { get; set; }
        public string? CapacityRange { get; set; }

        public string InstallationRatesJson { get; private set; } = "[]";
        public async Task OnGetAsync(string? billRef, string? customerName, string? mobile)
        {
            if (!string.IsNullOrWhiteSpace(BillRef))
            {
                LoadSparePartsByJobNo(BillRef.Trim());
            }


            jobSparesSalesAccList = await LoadjobSparesSalesAccAsync();
            jobWorkshopDisAccList = await LoadjobWorkshopDisAccAsync();
            jobWorkshopVATAccList = await LoadjobWorkshopVATAccAsync();
            jobWorkshopCashBankAccList = await LoadjobWorkshopCashBankAccAsync();
            jobWarrantyExpAccList = await LoadjobWarrantyExpAccAsync();
            jobWorkshopSalesLabourAccList = await LoadjobWorkshopSalesLabourAccAsync();
            jobWorkshopCardChargesAccList = await LoadjobWorkshopCardChargesAccAsync();


            BillRef = (billRef ?? BillRef ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(customerName)) CustomerName = customerName;
            if (!string.IsNullOrWhiteSpace(mobile)) Mobile = mobile;

            // Load spare parts first if TotalSparesAmount depends on SparePartsList
            // await LoadSparePartsAsync(BillRef);

            await LoadJobCardBillingAsync(BillRef);


            await LoadInstallationRatesAsync();



        }

        private async Task LoadInstallationRatesAsync()
        {
            var rates = new List<object>();

            await using var conn = (SqlConnection)CreateConnection();
            const string sql = @"
                SELECT SL, Product, Brand, CapacityRange, InstallationCharge, OpeningCharge, FittingCharge
                FROM [dbo].[JobCardInstallationCharge]
                ORDER BY ISNULL(SL, 999999), Brand, CapacityRange";

            await using var cmd = new SqlCommand(sql, conn);
            await conn.OpenAsync();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                rates.Add(new
                {
                    sl = reader["SL"] == DBNull.Value ? 0 : Convert.ToInt32(reader["SL"]),
                    product = reader["Product"]?.ToString() ?? "",
                    brand = reader["Brand"]?.ToString() ?? "",
                    capacity = reader["CapacityRange"]?.ToString() ?? "",
                    installation = reader["InstallationCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(reader["InstallationCharge"]),
                    opening = reader["OpeningCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(reader["OpeningCharge"]),
                    fitting = reader["FittingCharge"] == DBNull.Value ? 0.0 : Convert.ToDouble(reader["FittingCharge"])
                });
            }

            InstallationRatesJson = System.Text.Json.JsonSerializer.Serialize(rates);
        }

        private async Task LoadJobCardBillingAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
            {
                PartsCharge = TotalSparesAmount;
                return;
            }

            const string sql = @"
                    SELECT
                        JobNo,
                        PartsCharge,
                        InstallationCharge,
                        OpeningCharge,
                        FittingCharge,
                        ServiceCharge,
                        TakenAmount,
                        BillBrand,
                        CapacityRange
                    FROM dbo.JobCard
                    WHERE JobNo = @JobNo;";

            string connectionString = _config.GetConnectionString("MyConnectionSting")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            await using var conn = new SqlConnection(connectionString);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = jobNo.Trim();

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                PartsCharge = reader["PartsCharge"] == DBNull.Value ? TotalSparesAmount : Convert.ToDecimal(reader["PartsCharge"]);
                InstallationCharge = reader["InstallationCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["InstallationCharge"]);
                OpeningCharge = reader["OpeningCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["OpeningCharge"]);
                FittingCharge = reader["FittingCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["FittingCharge"]);
                ServiceCharge = reader["ServiceCharge"] == DBNull.Value ? 500m : Convert.ToDecimal(reader["ServiceCharge"]);
                TakenAmount = reader["TakenAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["TakenAmount"]);
                BillBrand = reader["BillBrand"] == DBNull.Value ? null : reader["BillBrand"].ToString()?.Trim();
                CapacityRange = reader["CapacityRange"] == DBNull.Value ? null : reader["CapacityRange"].ToString()?.Trim();
            }
            else
            {
                PartsCharge = TotalSparesAmount;
            }
        }

        public List<jobSparesSalesAcc> jobSparesSalesAccList { get; set; } = new();

        public class jobSparesSalesAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobSparesSalesAcc>> LoadjobSparesSalesAccAsync()
        {
            var spareParts = new List<jobSparesSalesAcc>();
            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Sales A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobSparesSalesAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }

        public List<jobWorkshopDisAcc> jobWorkshopDisAccList { get; set; } = new();

        public class jobWorkshopDisAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWorkshopDisAcc>> LoadjobWorkshopDisAccAsync()
        {
            var spareParts = new List<jobWorkshopDisAcc>();
            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Discount A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWorkshopDisAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }


        public List<jobWorkshopVATAcc> jobWorkshopVATAccList { get; set; } = new();

        public class jobWorkshopVATAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWorkshopVATAcc>> LoadjobWorkshopVATAccAsync()
        {
            var spareParts = new List<jobWorkshopVATAcc>();
            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'VAT A/C-Purchases/Sales Invoice')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWorkshopVATAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }


        public List<jobWorkshopCashBankAcc> jobWorkshopCashBankAccList { get; set; } = new();

        public class jobWorkshopCashBankAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWorkshopCashBankAcc>> LoadjobWorkshopCashBankAccAsync()
        {
            var spareParts = new List<jobWorkshopCashBankAcc>();
            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Cash Bank A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWorkshopCashBankAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }

        public List<jobWarrantyExpAcc> jobWarrantyExpAccList { get; set; } = new();

        public class jobWarrantyExpAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWarrantyExpAcc>> LoadjobWarrantyExpAccAsync()
        {
            var spareParts = new List<jobWarrantyExpAcc>();

            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Warranty Expenses A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWarrantyExpAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }


        public List<jobWorkshopSalesLabourAcc> jobWorkshopSalesLabourAccList { get; set; } = new();

        public class jobWorkshopSalesLabourAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWorkshopSalesLabourAcc>> LoadjobWorkshopSalesLabourAccAsync()
        {
            var spareParts = new List<jobWorkshopSalesLabourAcc>();

            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Sales Labour A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWorkshopSalesLabourAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }


        public List<jobWorkshopCardChargesAcc> jobWorkshopCardChargesAccList { get; set; } = new();

        public class jobWorkshopCardChargesAcc
        {
            public string AHead { get; set; } = string.Empty;

        }

        public async Task<List<jobWorkshopCardChargesAcc>> LoadjobWorkshopCardChargesAccAsync()
        {
            var spareParts = new List<jobWorkshopCardChargesAcc>();

            const string query = "SELECT AHead FROM dbo.TBLACC110050500 WHERE (GStatus = 'AH') AND (AccConfig = 'Job Card Charges A/C')";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new jobWorkshopCardChargesAcc
                {
                    AHead = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return spareParts;
        }

        private void LoadSparePartsByJobNo(string jobNo)
        {
            string connStr = _config.GetConnectionString("MyConnectionSting");

            const string sql = @"
                SELECT 
                    JobCardSparePartID,
                    JobNo,
                    PartsCode,
                    UsedSpareParts,
                    Quantity,
                    UnitPrice,
                    Discount,
                    LineTotal,
                    VAT,
                    InvoiceTotal,
                    Remarks
                FROM dbo.JobCardSparePart
                WHERE RTRIM(LTRIM(JobNo)) = @JobNo
                ORDER BY JobCardSparePartID ASC;";

            using (var con = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNo;
                con.Open();

                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        var item = new JobCardSparePartDto
                        {
                            JobCardSparePartID = rdr.GetInt32(rdr.GetOrdinal("JobCardSparePartID")),
                            JobNo = rdr["JobNo"]?.ToString() ?? "",
                            PartsCode = rdr["PartsCode"]?.ToString() ?? "",
                            UsedSpareParts = rdr["UsedSpareParts"]?.ToString() ?? "",
                            Quantity = rdr["Quantity"] != DBNull.Value ? Convert.ToDecimal(rdr["Quantity"]) : 0m,
                            UnitPrice = rdr["UnitPrice"] != DBNull.Value ? Convert.ToDecimal(rdr["UnitPrice"]) : 0m,
                            Discount = rdr["Discount"] != DBNull.Value ? Convert.ToDecimal(rdr["Discount"]) : 0m,
                            LineTotal = rdr["LineTotal"] != DBNull.Value ? Convert.ToDecimal(rdr["LineTotal"]) : 0m,
                            VAT = rdr["VAT"] != DBNull.Value ? Convert.ToDecimal(rdr["VAT"]) : 0m,
                            InvoiceTotal = rdr["InvoiceTotal"] != DBNull.Value ? Convert.ToDecimal(rdr["InvoiceTotal"]) : 0m,
                            Remarks = rdr["Remarks"]?.ToString() ?? ""
                        };

                        SparePartsList.Add(item);
                        TotalSparesAmount += item.LineTotal;
                    }
                }
            }
        }

        public class JobCardSparePartDto
        {
            public int JobCardSparePartID { get; set; }
            public string JobNo { get; set; }
            public string PartsCode { get; set; }
            public string UsedSpareParts { get; set; }
            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Discount { get; set; }
            public decimal LineTotal { get; set; }
            public decimal VAT { get; set; }
            public decimal InvoiceTotal { get; set; }
            public string Remarks { get; set; }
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
        }


        public async Task<IActionResult> OnPostUpdateBillAsync([FromBody] UpdateJobCardBillRequest input)
        {
            if (input is null || string.IsNullOrWhiteSpace(input.JobNo))
            {
                return BadRequest(new { success = false, message = "JobNo is required." });
            }

                        const string sql = @"
            UPDATE dbo.JobCard
            SET
                PartsCharge        = @PartsCharge,
                InstallationCharge = @InstallationCharge,
                OpeningCharge      = @OpeningCharge,
                FittingCharge      = @FittingCharge,
                ServiceCharge      = @ServiceCharge,
                TakenAmount        = @TakenAmount,
                BillBrand          = @BillBrand,
                CapacityRange      = @CapacityRange,
                JobStatus          = 'Close'
            WHERE JobNo = @JobNo;";

            try
            {
                string connectionString = _config.GetConnectionString("MyConnectionSting")
                    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

                await using var conn = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(sql, conn);

                cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = input.JobNo.Trim();
                cmd.Parameters.Add("@PartsCharge", SqlDbType.Decimal).Value = input.PartsCharge;
                cmd.Parameters.Add("@InstallationCharge", SqlDbType.Decimal).Value = input.InstallationCharge;
                cmd.Parameters.Add("@OpeningCharge", SqlDbType.Decimal).Value = input.OpeningCharge;
                cmd.Parameters.Add("@FittingCharge", SqlDbType.Decimal).Value = input.FittingCharge;
                cmd.Parameters.Add("@ServiceCharge", SqlDbType.Decimal).Value = input.ServiceCharge;
                cmd.Parameters.Add("@TakenAmount", SqlDbType.Decimal).Value = input.TakenAmount;

                var pBrand = cmd.Parameters.Add("@BillBrand", SqlDbType.VarChar, 50);
                pBrand.Value = string.IsNullOrWhiteSpace(input.BillBrand) ? DBNull.Value : input.BillBrand.Trim();

                var pCap = cmd.Parameters.Add("@CapacityRange", SqlDbType.VarChar, 50);
                pCap.Value = string.IsNullOrWhiteSpace(input.CapacityRange) ? DBNull.Value : input.CapacityRange.Trim();

                // Match your SQL Server column precision/scale if needed (e.g., decimal(18,2))
                foreach (SqlParameter p in cmd.Parameters)
                {
                    if (p.SqlDbType == SqlDbType.Decimal)
                    {
                        p.Precision = 18;
                        p.Scale = 2;
                    }
                }

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound(new { success = false, message = $"No JobCard found for JobNo '{input.JobNo}'." });
                }

                return new JsonResult(new { success = true, rowsAffected });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { success = false, message = $"Database error: {ex.Message}" });
            }
        }




        public List<SparePartsBalanceStatus> SparePartsBalanceStatusList { get; set; } = new();

        public class SparePartsBalanceStatus
        {
            public string Status { get; set; } = string.Empty;

        }

        public async Task<List<SparePartsBalanceStatus>> LoadSparePartsBalanceStatusAsync(string jobNo)
        {
            var sparePartsBalStatus = new List<SparePartsBalanceStatus>();

            // Selecting only Status (or use index 1 if selecting both JobNo, Status)
            const string query = @"SELECT Status
                           FROM dbo.JobCardSparePart
                           WHERE (Status = N'Unavailable') AND (JobNo = @JobNo)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = jobNo.Trim();
            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                sparePartsBalStatus.Add(new SparePartsBalanceStatus
                {
                    Status = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return sparePartsBalStatus;
        }

        // Add this Razor Page handler for JavaScript to call
        public async Task<IActionResult> OnGetCheckSparePartsStatusAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
            {
                return new JsonResult(new { hasUnavailable = false });
            }

            var statuses = await LoadSparePartsBalanceStatusAsync(jobNo);
            bool hasUnavailable = statuses.Any(s =>
                string.Equals(s.Status, "Unavailable", StringComparison.OrdinalIgnoreCase));

            return new JsonResult(new { hasUnavailable });
        }









    }
}