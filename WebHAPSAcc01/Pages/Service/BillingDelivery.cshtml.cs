using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Text.Json;
using static WebSacollex.Pages.Service.BillingDeliveryModel;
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

            jobSparesSalesAccList = await LoadjobSparesSalesAccAsync();
            jobWorkshopDisAccList = await LoadjobWorkshopDisAccAsync();
            jobWorkshopVATAccList = await LoadjobWorkshopVATAccAsync();
            jobWorkshopCashBankAccList = await LoadjobWorkshopCashBankAccAsync();
            jobWarrantyExpAccList = await LoadjobWarrantyExpAccAsync();
            jobWorkshopSalesLabourAccList = await LoadjobWorkshopSalesLabourAccAsync();
            jobWorkshopCardChargesAccList = await LoadjobWorkshopCardChargesAccAsync();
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
                                SELECT     TOP (100) PERCENT 0 AS AssetId, JobNo AS TicketNo, CustomerMobile AS PrimaryPhone, CustomerName, Brand AS ProductName, Barcode AS SerialNumber, JobStatus AS Status
                                FROM         dbo.JobCard
                                WHERE     (JobStatus = 'Billing')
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
            public string? TransportType { get; set; }
            public string? CourierIdentificationRecv { get; set; }
            public string? CourierIdentificationDelv { get; set; }
            public string? ReceiverID { get; set; }
            public string? ReceiverName { get; set; }
            public decimal LabourHrRate { get; set; }
            public decimal TotalLabour { get; set; }
            public decimal TotalSpares { get; set; }
            public DateTime? DeliveryDateTime { get; set; }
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
        SELECT 
            JobNo, CustomerMobile, CustomerName, WarrantyStatus, ServiceCenterName, 
            JobCompletedDate, LabourHr, CustomerType, TransportType, 
            CourierIdentificationRecv, CourierIdentificationDelv, ReceiverID, 
            ReceiverName, LabourHrRate, TotalLabour, TotalSpares, DeliveryDateTime
        FROM dbo.JobCard
        WHERE (JobNo = @JobNo)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = jobNo; // Safer than AddWithValue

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
                    CustomerType = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),

                    // Completed remaining properties (indices 8 to 16)
                    TransportType = reader.IsDBNull(8) ? null : reader.GetString(8),
                    CourierIdentificationRecv = reader.IsDBNull(9) ? null : reader.GetString(9),
                    CourierIdentificationDelv = reader.IsDBNull(10) ? null : reader.GetString(10),
                    ReceiverID = reader.IsDBNull(11) ? null : reader.GetString(11),
                    ReceiverName = reader.IsDBNull(12) ? null : reader.GetString(12),
                    LabourHrRate = reader.IsDBNull(13) ? 0m : Convert.ToDecimal(reader.GetValue(13)),
                    TotalLabour = reader.IsDBNull(14) ? 0m : Convert.ToDecimal(reader.GetValue(14)),
                    TotalSpares = reader.IsDBNull(15) ? 0m : Convert.ToDecimal(reader.GetValue(15)),
                    DeliveryDateTime = reader.IsDBNull(16) ? null : reader.GetDateTime(16)
                });
            }

            return customerInfoList;
        }


        public class SparePartItem
        {
            public string JobNo { get; set; } = string.Empty;
            public string PartsCode { get; set; } = string.Empty;
            public string UsedSpareParts { get; set; } = string.Empty;
            public decimal Quantity { get; set; } = 1;
            public decimal UnitPrice { get; set; } = 0;
            public decimal Discount { get; set; } = 0;
            public string? Remarks { get; set; }
        }
        public async Task<IActionResult> OnGetJobCardSparePartsAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
            {
                return BadRequest(new { message = "JobNo is required." });
            }

            var items = new List<SparePartItem>();

            const string sql = @"
        SELECT
            JobNo,
            PartsCode,
            UsedSpareParts,
            Quantity,
            Discount,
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
            int ordDiscount = reader.GetOrdinal("Discount");
            int ordRemarks = reader.GetOrdinal("Remarks");
            int ordUnitPrice = reader.GetOrdinal("UnitPrice");

            while (await reader.ReadAsync())
            {
                items.Add(new SparePartItem
                {
                    JobNo = reader.IsDBNull(ordJobNo) ? string.Empty : reader.GetString(ordJobNo),
                    PartsCode = reader.IsDBNull(ordPartsCode) ? string.Empty : reader.GetString(ordPartsCode),
                    UsedSpareParts = reader.IsDBNull(ordUsedSpareParts) ? string.Empty : reader.GetString(ordUsedSpareParts),
                    Quantity = reader.IsDBNull(ordQuantity) ? 1m : reader.GetDecimal(ordQuantity),
                    Discount = reader.IsDBNull(ordDiscount) ? 0m : reader.GetDecimal(ordDiscount),
                    UnitPrice = reader.IsDBNull(ordUnitPrice) ? 0m : reader.GetDecimal(ordUnitPrice),
                    Remarks = reader.IsDBNull(ordRemarks) ? null : reader.GetString(ordRemarks)
                });
            }

            return new JsonResult(items);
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




        public class JobCardBill
        {
            public string JobNo { get; set; } = string.Empty;
            public string? TransportType { get; set; }
            public string? CourierIdentificationRecv { get; set; }
            public string? CourierIdentificationDelv { get; set; }
            public string? ReceiverID { get; set; }
            public string? ReceiverName { get; set; }
            public decimal LabourHrRate { get; set; }
            public decimal TotalLabour { get; set; }
            public decimal TotalSpares { get; set; }
            public DateTime? DeliveryDateTime { get; set; }
            public string? JobStatus { get; set; }
        }

        public async Task<IActionResult> OnPostUpdateJobCardBillAsync([FromBody] List<JobCardBill> model)
        {
            if (model == null || !model.Any())
                return BadRequest(new { success = false, message = "No items received." });

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                await conn.OpenAsync();

                await using var transaction = (SqlTransaction)await conn.BeginTransactionAsync();

                const string updateSql = @"
                UPDATE dbo.JobCard
                SET
                    TransportType = @TransportType,
                    CourierIdentificationRecv = @CourierIdentificationRecv,
                    CourierIdentificationDelv = @CourierIdentificationDelv,
                    ReceiverID = @ReceiverID,
                    ReceiverName = @ReceiverName,
                    LabourHrRate = @LabourHrRate,
                    TotalLabour = @TotalLabour,
                    TotalSpares = @TotalSpares,
                    DeliveryDateTime = @DeliveryDateTime, JobStatus = @JobStatus
                WHERE JobNo = @JobNo;
                ";

                int updatedCount = 0;

                foreach (var item in model)
                {
                    if (string.IsNullOrWhiteSpace(item.JobNo))
                        continue;

                    await using var cmd = new SqlCommand(updateSql, conn, transaction);

                    cmd.Parameters.Add("@JobNo", System.Data.SqlDbType.NVarChar, 50).Value = item.JobNo.Trim();
                    cmd.Parameters.Add("@TransportType", System.Data.SqlDbType.NVarChar, 50).Value =
                        string.IsNullOrWhiteSpace(item.TransportType) ? DBNull.Value : item.TransportType.Trim();
                    cmd.Parameters.Add("@CourierIdentificationRecv", System.Data.SqlDbType.NVarChar, 100).Value =
                        string.IsNullOrWhiteSpace(item.CourierIdentificationRecv) ? DBNull.Value : item.CourierIdentificationRecv.Trim();
                    cmd.Parameters.Add("@CourierIdentificationDelv", System.Data.SqlDbType.NVarChar, 100).Value =
                        string.IsNullOrWhiteSpace(item.CourierIdentificationDelv) ? DBNull.Value : item.CourierIdentificationDelv.Trim();
                    cmd.Parameters.Add("@ReceiverID", System.Data.SqlDbType.NVarChar, 50).Value =
                        string.IsNullOrWhiteSpace(item.ReceiverID) ? DBNull.Value : item.ReceiverID.Trim();
                    cmd.Parameters.Add("@ReceiverName", System.Data.SqlDbType.NVarChar, 150).Value =
                        string.IsNullOrWhiteSpace(item.ReceiverName) ? DBNull.Value : item.ReceiverName.Trim();

                    var pLabourRate = cmd.Parameters.Add("@LabourHrRate", System.Data.SqlDbType.Decimal);
                    pLabourRate.Precision = 18;
                    pLabourRate.Scale = 2;
                    pLabourRate.Value = item.LabourHrRate;

                    var pTotalLabour = cmd.Parameters.Add("@TotalLabour", System.Data.SqlDbType.Decimal);
                    pTotalLabour.Precision = 18;
                    pTotalLabour.Scale = 2;
                    pTotalLabour.Value = item.TotalLabour;

                    var pTotalSpares = cmd.Parameters.Add("@TotalSpares", System.Data.SqlDbType.Decimal);
                    pTotalSpares.Precision = 18;
                    pTotalSpares.Scale = 2;
                    pTotalSpares.Value = item.TotalSpares;

                    var pDeliveryDate = cmd.Parameters.Add("@DeliveryDateTime", System.Data.SqlDbType.DateTime);
                    pDeliveryDate.Value = item.DeliveryDateTime.HasValue ? item.DeliveryDateTime.Value : DBNull.Value;

                    cmd.Parameters.Add("@JobStatus", System.Data.SqlDbType.NVarChar, 50).Value =
                        string.IsNullOrWhiteSpace(item.JobStatus) ? DBNull.Value : item.JobStatus.Trim();

                    updatedCount += await cmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                if (updatedCount == 0)
                    return NotFound(new { success = false, message = "No matching record found to update." });

                return new JsonResult(new
                {
                    success = true,
                    updatedCount,
                    message = "Saved/Updated successfully!"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Internal server error: {ex.Message}" });
            }
        }



        public class SparePartUpdateDto
        {
            public string JobNo { get; set; } = string.Empty;
            public string PartsCode { get; set; } = string.Empty;
            public decimal UnitPrice { get; set; }
            public decimal Discount { get; set; }
        }


        public async Task<IActionResult> OnPostUpdateJobCardSparePartsAsync([FromBody] List<SparePartUpdateDto> items)
            {
                if (items == null || items.Count == 0)
                {
                    return BadRequest(new { message = "No spare parts data provided to update." });
                }

                const string sql = @"
                UPDATE dbo.JobCardSparePart
                SET UnitPrice = @UnitPrice,
                    Discount = @Discount
                WHERE JobNo = @JobNo
                  AND PartsCode = @PartsCode;";

                try
                {
                    await using var conn = (SqlConnection)CreateConnection();
                    await conn.OpenAsync();

                    await using var tx = await conn.BeginTransactionAsync();

                    try
                    {
                        foreach (var item in items)
                        {
                            if (string.IsNullOrWhiteSpace(item.JobNo) || string.IsNullOrWhiteSpace(item.PartsCode))
                                continue;

                            if (item.UnitPrice < 0 || item.Discount < 0)
                                return BadRequest(new { message = $"Invalid negative price/discount for part {item.PartsCode}." });

                            await using var cmd = new SqlCommand(sql, conn, (SqlTransaction)tx);
                            cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = item.JobNo.Trim();
                            cmd.Parameters.Add("@PartsCode", SqlDbType.VarChar, 50).Value = item.PartsCode.Trim();
                            cmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = item.UnitPrice;
                            cmd.Parameters["@UnitPrice"].Precision = 18;
                            cmd.Parameters["@UnitPrice"].Scale = 2;

                            cmd.Parameters.Add("@Discount", SqlDbType.Decimal).Value = item.Discount;
                            cmd.Parameters["@Discount"].Precision = 18;
                            cmd.Parameters["@Discount"].Scale = 2;

                            await cmd.ExecuteNonQueryAsync();
                        }

                        await tx.CommitAsync();
                        return new JsonResult(new { success = true, updatedCount = items.Count });
                    }
                    catch
                    {
                        await tx.RollbackAsync();
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Failed to update spare parts.", detail = ex.Message });
                }
            }








}
}
