using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using WebHAPSAcc01.Models;
using static WebSacollex.Pages.Home.ApprovalTemplateModel;

namespace WebSacollex.Pages.Service
{
    public class JobCardModel : PageModel
    {
        private readonly IConfiguration _config;

        public JobCardModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
           new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [BindProperty]
        public List<int> SelectedComplainTypeIds { get; set; } = new();

        public string? JobRefNumber { get; set; }

        public async Task OnGetAsync(DateTime jobDate)
        {

            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;


            if (jobDate == DateTime.MinValue)
            {
                jobDate = DateTime.Now;
            }

            JobRefNumber = await GetLastJobRefNumberAsync(jobDate);
            myComplainCategories = await LoadComplainCategoriesAsync();
            Branches = await LoadBranchesAsync();
            PendingJobList = await LoadPendingJobAsync();
        }

        private async Task<string> GetLastJobRefNumberAsync(DateTime jobDate)
        {
            // Generate next sequential job number: JOB-2026/11-002
            string prefix = $"JOB-{jobDate:yyyy/MM}-";

            const string query = @"SELECT ISNULL(MAX(CAST(RIGHT(JobNo, 3) AS INT)), 0) + 1
                           FROM dbo.vwJobCardRef WITH (UPDLOCK, HOLDLOCK)
                           WHERE JobNo LIKE @Prefix
                             AND LEN(JobNo) = @ExpectedLength;";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            cmd.Parameters.Add("@Prefix", SqlDbType.NVarChar).Value = $"{prefix}%";
            cmd.Parameters.Add("@ExpectedLength", SqlDbType.Int).Value = prefix.Length + 3;

            await conn.OpenAsync();
            await using SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync();
            cmd.Transaction = tx;

            try
            {
                int nextSequence = 1;

                await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync() && !reader.IsDBNull(0))
                {
                    nextSequence = Convert.ToInt32(reader.GetValue(0));
                }

                await reader.CloseAsync();

                string jobNo = $"{prefix}{nextSequence:D3}";

                await tx.CommitAsync();
                return jobNo;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public List<ComplainCategories> myComplainCategories { get; set; } = new();

        public class ComplainCategories
        {
            public int ComplainTypeID { get; set; }
            public string ComplainTypeName { get; set; } = string.Empty;
        }

        public async Task<List<ComplainCategories>> LoadComplainCategoriesAsync()
        {
            var categories = new List<ComplainCategories>();

            const string query = @"
                                SELECT ComplainTypeID, ComplainTypeName
                                FROM dbo.JobCardComplainType
                                WHERE IsActive = 1
                                ORDER BY DisplayOrder, ComplainTypeName;";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                categories.Add(new ComplainCategories
                {
                    ComplainTypeID = reader.GetInt32(0),
                    ComplainTypeName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return categories;
        }



        public List<BranchModel> Branches { get; set; } = new();

        public class BranchModel
        {
            public int BrID { get; set; }

            public String BrName { get; set; } = "";

            public String BrAddress { get; set; }
            public String BrContact { get; set; }


        }

        private async Task<List<BranchModel>> LoadBranchesAsync()
        {
            var branches = new List<BranchModel>();
            var username = HttpContext.Session.GetString("Username");

            string query;

            if (username == "Admin")
            {
                query = @"
            SELECT BrID, BrName
            FROM dbo.TBLACC110050250
            ORDER BY BrName;";
            }
            else
            {
                if (string.IsNullOrWhiteSpace(username))
                {
                    return branches;
                }

                query = @"
            SELECT u.Id, b.BrName
            FROM dbo.TBLCOM110070105 AS u
            INNER JOIN dbo.TBLACC110050250 AS b
                ON u.Id = b.BrID
            WHERE u.UserName = @UserName
              AND u.ModuleName = N'Branch'
            ORDER BY b.BrName;";
            }

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            if (username != "Admin")
            {
                cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 100).Value = username;
            }

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                branches.Add(new BranchModel
                {
                    BrID = reader.GetInt32(0),
                    BrName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return branches;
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
                            SELECT     TOP (100) PERCENT dbo.CC_CustomerProducts.AssetId, dbo.CC_Complaints.TicketNo, dbo.CC_Customers.PrimaryPhone, dbo.CC_Customers.CustomerName, 
                                                  dbo.CC_CustomerProducts.ProductName, dbo.CC_CustomerProducts.SerialNumber, dbo.CC_Complaints.Status
                            FROM         dbo.CC_Complaints INNER JOIN
                                                  dbo.CC_CustomerProducts ON dbo.CC_Complaints.AssetId = dbo.CC_CustomerProducts.AssetId INNER JOIN
                                                  dbo.CC_Customers ON dbo.CC_Complaints.CustomerId = dbo.CC_Customers.CustomerId
                            WHERE     (dbo.CC_Complaints.Status = 'Open')
                            ORDER BY dbo.CC_Complaints.TicketNo";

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


        public List<JobCustomerDetails> JobCustomerDetailsList { get; set; } = new();

        public class JobCustomerDetails
        {
            public string JobNo { get; set; } = string.Empty;
            public string ProductName { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        public async Task<List<JobCustomerDetails>> LoadJoCustomerDetailsAsync()
        {
            var jobCustomerDetails = new List<JobCustomerDetails>();

            const string query = @"
                            SELECT     TOP (100) PERCENT dbo.CC_Complaints.TicketNo, dbo.CC_CustomerProducts.ProductName, dbo.CC_CustomerProducts.SerialNumber, dbo.CC_Complaints.Status
                            FROM         dbo.CC_Complaints INNER JOIN
                                                  dbo.CC_CustomerProducts ON dbo.CC_Complaints.AssetId = dbo.CC_CustomerProducts.AssetId
                            WHERE     (dbo.CC_Complaints.Status = 'Open')
                            ORDER BY dbo.CC_Complaints.TicketNo";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                jobCustomerDetails.Add(new JobCustomerDetails
                {
                    JobNo = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ProductName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    SerialNumber = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    Status = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
                });
            }

            return jobCustomerDetails;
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


        public List<CustomerInfo> CustomerInfoList { get; set; } = new();

        public class CustomerInfo
        {
            public string JobNo { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string PrimaryPhone { get; set; } = string.Empty;
            public string AlternatePhone { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public string IssueCategory { get; set; } = string.Empty;
            public string ProductName { get; set; } = string.Empty;
        }

        public async Task<List<CustomerInfo>> LoadCustomerInfoAsync(string jobNo)
        {
            var customerInfoList = new List<CustomerInfo>();

            const string query = @"
                           SELECT     TOP (100) PERCENT dbo.CC_Complaints.TicketNo, dbo.CC_Customers.CustomerName, dbo.CC_Customers.PrimaryPhone, dbo.CC_Customers.AlternatePhone, dbo.CC_Customers.Address, 
                                                  dbo.CC_CustomerProducts.SerialNumber, dbo.CC_Complaints.IssueCategory, dbo.CC_CustomerProducts.ProductName
                            FROM         dbo.CC_Complaints INNER JOIN
                                                  dbo.CC_Customers ON dbo.CC_Complaints.CustomerId = dbo.CC_Customers.CustomerId INNER JOIN
                                                  dbo.CC_CustomerProducts ON dbo.CC_Complaints.AssetId = dbo.CC_CustomerProducts.AssetId
                            WHERE     (dbo.CC_Complaints.TicketNo = @JobNo)
                            ORDER BY dbo.CC_Complaints.TicketNo";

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
                    CustomerName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    PrimaryPhone = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    AlternatePhone = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    Address = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    SerialNumber = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    IssueCategory = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                    ProductName = reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
                });
            }

            return customerInfoList;
        }


        public class BarcodeDetails
        {
            public DateTime TDate { get; set; } = DateTime.MinValue;
            public string Ref { get; set; } = string.Empty;
            public string ItemCode{ get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string ProductID { get; set; } = string.Empty;
            public string DealerCode { get; set; } = string.Empty;
            public string DealerName { get; set; } = string.Empty;
            public string DealerContact { get; set; } = string.Empty;
            public string DealerAddress { get; set; } = string.Empty;
            public string Brand { get; set; } = string.Empty;
            public string ProductName { get; set; } = string.Empty;

        }

        public async Task<IActionResult> OnGetBarcodeInfoAsync(string productID)
        {
            if (string.IsNullOrWhiteSpace(productID))
                return BadRequest(new { message = "ProductID is required." });

            try
            {
                var list = await LoadBarcodeInfoAsync(productID);
                var barcode = list.FirstOrDefault();

                if (barcode == null)
                    return NotFound(new { message = "Barcode info not found." });

                return new JsonResult(barcode);
            }
            catch (Exception ex)
            {
                // Returns the exact C# / SQL error message so you can inspect it in DevTools -> Network -> Response
                return StatusCode(500, new { message = ex.Message, detail = ex.InnerException?.Message });
            }
        }

        public async Task<List<BarcodeDetails>> LoadBarcodeInfoAsync(string productID)
        {
            var barcodeDetailsList = new List<BarcodeDetails>();

            const string query = @"
                                SELECT     TOP (1) PERCENT dbo.TBLSTC700UNDTLS.TDate, dbo.TBLSTC700UNDTLS.Ref, dbo.TBLSTC700UNDTLS.ItemCode, dbo.TBLSTC700UNDTLS.ItemName, dbo.TBLSTC700UNDTLS.ProductID, 
                                              dbo.TBLACC110050500.SL AS DealerCode, dbo.TBLSTC700UNDTLS.ControlAcc AS DealerName, dbo.TBLSTC700UNDTLS.CustContact AS DealerContact, 
                                              dbo.TBLSTC700UNDTLS.CustAddress AS DealerAddress, dbo.TBLSTC7000207990.Brand, dbo.TBLSTC7000207990.ProductName
                        FROM         dbo.TBLSTC700UNDTLS INNER JOIN
                                              dbo.TBLACC110050500 ON dbo.TBLSTC700UNDTLS.ControlAcc = dbo.TBLACC110050500.AHead INNER JOIN
                                              dbo.TBLSTC7000207990 ON dbo.TBLSTC700UNDTLS.ItemCode = dbo.TBLSTC7000207990.ItemCode
                        WHERE     (dbo.TBLSTC700UNDTLS.ProductID = @ProductID)
                        ORDER BY dbo.TBLSTC700UNDTLS.TDate DESC";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@ProductID", productID);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                barcodeDetailsList.Add(new BarcodeDetails
                {
                    TDate = reader.IsDBNull(0) ? DateTime.MinValue : Convert.ToDateTime(reader[0]),
                    Ref = reader.IsDBNull(1) ? string.Empty : reader[1].ToString() ?? string.Empty,
                    ItemCode = reader.IsDBNull(2) ? string.Empty : reader[2].ToString() ?? string.Empty,
                    ItemName = reader.IsDBNull(3) ? string.Empty : reader[3].ToString() ?? string.Empty,
                    ProductID = reader.IsDBNull(4) ? string.Empty : reader[4].ToString() ?? string.Empty,
                    DealerCode = reader.IsDBNull(5) ? string.Empty : reader[5].ToString() ?? string.Empty,
                    DealerName = reader.IsDBNull(6) ? string.Empty : reader[6].ToString() ?? string.Empty,
                    DealerContact = reader.IsDBNull(7) ? string.Empty : reader[7].ToString() ?? string.Empty,
                    DealerAddress = reader.IsDBNull(8) ? string.Empty : reader[8].ToString() ?? string.Empty,
                    Brand = reader.IsDBNull(9) ? string.Empty : reader[9].ToString() ?? string.Empty,
                    ProductName = reader.IsDBNull(10) ? string.Empty : reader[10].ToString() ?? string.Empty
                });
            }

            return barcodeDetailsList;
        }


        public class UpdateSerialNumberRequest
        {
            public int? AssetId { get; set; }
            public string SerialNumber { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnPostUpdateSerialNumberAsync([FromBody] List<UpdateSerialNumberRequest> model)
        {
            if (model == null || !model.Any())
                return BadRequest(new { success = false, message = "No items received." });

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                await conn.OpenAsync();

                await using var transaction = (SqlTransaction)await conn.BeginTransactionAsync();

                // Match by row Id (and CustomerId when provided) so SerialNumber can actually change
                const string query = @"
                                UPDATE CC_CustomerProducts
                                SET SerialNumber = @SerialNumber
                                WHERE AssetId = @Id;";

                int updatedCount = 0;

                foreach (var item in model)
                {
                    if (!item.AssetId.HasValue || string.IsNullOrWhiteSpace(item.SerialNumber))
                        continue;

                    await using var cmd = new SqlCommand(query, conn, transaction);
                    cmd.Parameters.Add("@Id", System.Data.SqlDbType.Int).Value = item.AssetId.Value;
                    cmd.Parameters.Add("@SerialNumber", System.Data.SqlDbType.NVarChar, 100).Value = item.SerialNumber.Trim();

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




        public class ProductionDateModel
        {
            public DateTime ProductionDate { get; set; } = DateTime.MinValue;
          
        }

        public async Task<IActionResult> OnGetProductionDateInfoAsync(string productID)
        {
            if (string.IsNullOrWhiteSpace(productID))
                return BadRequest(new { message = "ProductID is required." });

            try
            {
                var list = await LoadProductionDateInfoAsync(productID);
                var productionDateInfo = list.FirstOrDefault();

                if (productionDateInfo == null)
                    return NotFound(new { message = "Production date info not found." });
                return new JsonResult(productionDateInfo);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.InnerException?.Message });
            }
        }

        public async Task<List<ProductionDateModel>> LoadProductionDateInfoAsync(string productID)
        {
            var productionDateList = new List<ProductionDateModel>();

            const string query = @"
                                SELECT     TOP (1) PERCENT TDate
                                FROM         dbo.TBLSTC700UNIQUE
                                WHERE     (ProductID = @ProductID)
                                ORDER BY TDate";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@ProductID", productID);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                productionDateList.Add(new ProductionDateModel
                {
                    ProductionDate = reader.IsDBNull(0) ? DateTime.MinValue : Convert.ToDateTime(reader[0])
                });
            }
                  

            return productionDateList;
        }













    }
}
