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

        [BindProperty(SupportsGet = true)]
        public string BillRef { get; set; }

        [BindProperty(SupportsGet = true)]
        public string CustomerName { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Mobile { get; set; }

        public List<JobCardSparePartDto> SparePartsList { get; set; } = new List<JobCardSparePartDto>();
        public decimal TotalSparesAmount { get; set; } = 0m;

        public void OnGet()
        {
            if (!string.IsNullOrWhiteSpace(BillRef))
            {
                LoadSparePartsByJobNo(BillRef.Trim());
            }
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