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

        public async Task OnGetAsync()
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




    }
}