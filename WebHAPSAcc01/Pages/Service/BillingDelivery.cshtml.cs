using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Text.Json;
using static WebSacollex.Pages.Service.JobCardModel;

namespace WebSacollex.Pages.Service
{
    public class BillingDeliveryModel : PageModel
    {

        private readonly IConfiguration _config;

        public BillingDeliveryModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
           new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [BindProperty]
        public List<int> SelectedComplainTypeIds { get; set; } = new();

        public string? JobRefNumber { get; set; }

        public async Task OnGetAsync()
        {

            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            PendingJobList = await LoadPendingJobAsync();



        }


        public List<PendingJob> PendingJobList { get; set; } = new();

        public class PendingJob
        {
            public int AssetId { get; set; } = 0;
            public string JobNo { get; set; } = string.Empty;
            public string PrimaryPhone { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string ProductName { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        public async Task<List<PendingJob>> LoadPendingJobAsync()
        {
            var pendingJobs = new List<PendingJob>();

            const string query = @"
                                SELECT     cp.AssetId, c.TicketNo, cust.PrimaryPhone, cust.CustomerName, cp.ProductName, cp.SerialNumber, c.Status
                                FROM         dbo.CC_Complaints AS c INNER JOIN
                                                      dbo.CC_CustomerProducts AS cp ON c.AssetId = cp.AssetId INNER JOIN
                                                      dbo.CC_Customers AS cust ON c.CustomerId = cust.CustomerId
                                WHERE     (c.Status = 'Open')
                                UNION ALL
                                SELECT     TOP (100) PERCENT 0 AS AssetId, JobNo AS TicketNo, CustomerMobile AS PrimaryPhone, CustomerName, Brand AS ProductName, Barcode AS SerialNumber, JobStatus AS Status
                                FROM         dbo.JobCard
                                WHERE     (JobStatus = 'In Progress')
                                ORDER BY TicketNo";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                pendingJobs.Add(new PendingJob
                {
                    AssetId = reader.GetInt32(0),
                    JobNo = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    PrimaryPhone = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    CustomerName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    ProductName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    SerialNumber = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Status = reader.IsDBNull(6) ? string.Empty : reader.GetString(6)
                });
            }

            return pendingJobs;
        }



        public List<SpareParts> sparePartsList { get; set; } = new();

        public class SpareParts
        {
            public string ItemCode { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;

        }



        public async Task<List<SpareParts>> LoadSparePartsAsync()
        {
            var spareParts = new List<SpareParts>();

            const string query = @"
                                   SELECT     TOP (100) PERCENT ItemCode, ItemName
                                FROM         dbo.TBLSTC7000207990
                                WHERE     (ProductName = N'Service Center')
                                ORDER BY ItemCode";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                spareParts.Add(new SpareParts
                {
                    ItemCode = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ItemName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return spareParts;
        }





        public List<CustomerInfo> CustomerInfoList { get; set; } = new();

        public class CustomerInfo
        {
            public string JobNo { get; set; } = string.Empty;
            public string CustomerMobile { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string WarrantyStatus { get; set; } = string.Empty;
            public string ServiceCenterName { get; set; } = string.Empty;
            public DateTime JobCompletedDate { get; set; } = DateTime.MinValue;
            public double LabourHr { get; set; } = 0;
            public string CustomerType { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetCustomerInfoAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
                return BadRequest(new { message = "JobNo is required." });

            var list = await LoadCustomerInfoAsync(jobNo);
            var customer = list.FirstOrDefault();

            if (customer == null)
                return NotFound(new { message = "Customer info not found." });

            return new JsonResult(customer);
        }



        public async Task<List<CustomerInfo>> LoadCustomerInfoAsync(string jobNo)
        {
            var customerInfoList = new List<CustomerInfo>();

            const string query = @"
                  SELECT     JobNo, CustomerMobile, CustomerName, WarrantyStatus, ServiceCenterName, JobCompletedDate, LabourHr, CustomerType
                    FROM         dbo.JobCard
                    WHERE     (JobNo = @JobNo)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@JobNo", jobNo);
            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                customerInfoList.Add(new CustomerInfo
                {
                    JobNo = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    CustomerMobile = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    CustomerName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    WarrantyStatus = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    ServiceCenterName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    JobCompletedDate = reader.IsDBNull(5) ? DateTime.MinValue : reader.GetDateTime(5),
                    LabourHr = reader.IsDBNull(6) ? 0 : Convert.ToDouble(reader.GetValue(6)),
                    CustomerType = reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
                });
            }

            return customerInfoList;
        }



        public async Task<IActionResult> OnGetJobCardSparePartsAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
            {
                return BadRequest(new { message = "JobNo is required." });
            }

            var items = new List<SparePartItemDto>();

            const string sql = @"
        SELECT
            JobNo,
            PartsCode,
            UsedSpareParts,
            Quantity,
            Remarks,
            UnitPrice
        FROM JobCardSparePart
        WHERE JobNo = @JobNo
        ORDER BY JobCardSparePartID ASC;";


            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNo.Trim();

            await using var reader = await cmd.ExecuteReaderAsync();

            int ordJobNo = reader.GetOrdinal("JobNo");
            int ordPartsCode = reader.GetOrdinal("PartsCode");
            int ordUsedSpareParts = reader.GetOrdinal("UsedSpareParts");
            int ordQuantity = reader.GetOrdinal("Quantity");
            int ordRemarks = reader.GetOrdinal("Remarks");
            int ordUnitPrice = reader.GetOrdinal("UnitPrice");

            while (await reader.ReadAsync())
            {
                items.Add(new SparePartItemDto
                {
                    JobNo = reader.IsDBNull(ordJobNo) ? string.Empty : reader.GetString(ordJobNo),
                    PartsCode = reader.IsDBNull(ordPartsCode) ? string.Empty : reader.GetString(ordPartsCode),
                    UsedSpareParts = reader.IsDBNull(ordUsedSpareParts) ? string.Empty : reader.GetString(ordUsedSpareParts),
                    Quantity = reader.IsDBNull(ordQuantity) ? 1m : reader.GetDecimal(ordQuantity),
                    Remarks = reader.IsDBNull(ordRemarks) ? null : reader.GetString(ordRemarks),
                    UnitPrice = reader.IsDBNull(ordUnitPrice) ? 0m : reader.GetDecimal(ordUnitPrice)
                });
            }

            return new JsonResult(items);
        }








    }
}
