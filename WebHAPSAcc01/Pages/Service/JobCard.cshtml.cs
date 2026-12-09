using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Text.Json;
using WebHAPSAcc01.Models;
using static WebSacollex.Pages.CallCenter.AgentConsoleModel;
using static WebSacollex.Pages.Home.ApprovalTemplateModel;
using static WebSacollex.Pages.Service.JobCardModel;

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
            technicaianList = await LoadTechnicaianAsync();
            sparePartsList = await LoadSparePartsAsync();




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

            //const string query = @"
            //                SELECT     TOP (100) PERCENT dbo.CC_CustomerProducts.AssetId, dbo.CC_Complaints.TicketNo, dbo.CC_Customers.PrimaryPhone, dbo.CC_Customers.CustomerName, 
            //                                      dbo.CC_CustomerProducts.ProductName, dbo.CC_CustomerProducts.SerialNumber, dbo.CC_Complaints.Status
            //                FROM         dbo.CC_Complaints INNER JOIN
            //                                      dbo.CC_CustomerProducts ON dbo.CC_Complaints.AssetId = dbo.CC_CustomerProducts.AssetId INNER JOIN
            //                                      dbo.CC_Customers ON dbo.CC_Complaints.CustomerId = dbo.CC_Customers.CustomerId
            //                WHERE     (dbo.CC_Complaints.Status = 'Open')
            //                ORDER BY dbo.CC_Complaints.TicketNo";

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
            public string ItemCode { get; set; } = string.Empty;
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


        public List<Technicaian> technicaianList { get; set; } = new();

        public class Technicaian
        {
            public string Id { get; set; } = string.Empty;
            public string TechnicianName { get; set; } = string.Empty;

        }


        public async Task<List<Technicaian>> LoadTechnicaianAsync()
        {
            var technicaians = new List<Technicaian>();

            const string query = @"
                                SELECT     TOP (100) PERCENT Id, TechnicianName
                                FROM         dbo.TBL_TECHNICIAN
                                ORDER BY Id";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicaians.Add(new Technicaian
                {
                    Id = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    TechnicianName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return technicaians;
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




        public class JobCardInputModel
        {
            // Job & Service Center Info
            public string JobNo { get; set; } = string.Empty;
            public DateTime? ReceivedDateTime { get; set; } = DateTime.Now;
            public string ServiceCenterName { get; set; } = string.Empty;
            public string? ComplainType { get; set; }
            public string? CustomerType { get; set; }

            // Customer Info
            public string CustomerName { get; set; } = string.Empty;
            public string? Address { get; set; }
            public string? CustomerMobile { get; set; }
            public string? CustomerMobileAlt { get; set; }

            // Product & Warranty Info
            public string? Brand { get; set; }
            public string? Segment { get; set; }
            public string Model { get; set; } = string.Empty;
            public string? Barcode { get; set; }
            public string? DealerCode { get; set; }
            public string? DealerName { get; set; }
            public string? DealerAddress { get; set; }
            public string? DealerContactNumber { get; set; }
            public string? WarrantyStatus { get; set; }
            public string? DisplayProduct { get; set; }
            public DateTime? ProductionDate { get; set; }
            public DateTime? FactoryWarehouseDeliveryDate { get; set; }
            public DateTime? SalesDate { get; set; }
            public DateTime? WarrantyCardSalesDate { get; set; }
            public string? CustomerProblem { get; set; }

            // Technician & Diagnosis Info
            public DateTime? ServiceEngineerAssignDate { get; set; }
            public string? TechnicianID { get; set; }
            public string? TechnicianName { get; set; }
            public string? ProblematicPCBBarcode { get; set; }
            public string? TechnicianFoundProblem { get; set; }
            public string? TechnicianSolution { get; set; }
            public string? ReplacementBatteryBarcode { get; set; }
            public string? TechnicianRemarks { get; set; }

            // Charges, Status & Delivery Info
            public decimal ServiceCharge { get; set; } = 0m;
            public decimal PartsCharge { get; set; } = 0m;
            public decimal TakenAmount { get; set; } = 0m;
            public string? HAPSBillNumber { get; set; }
            public string? FaultyType { get; set; }
            public string JobStatus { get; set; } = "In Progress";
            public string? ServiceType { get; set; }
            public DateTime? JobCompletedDate { get; set; }
            public DateTime? DeliveryDateTime { get; set; }
            public string? TransportType { get; set; }
            public string? CourierIdentificationRecv { get; set; }
            public string? CourierIdentificationDelv { get; set; }
            public string? ReceiverID { get; set; }
            public string? ReceiverName { get; set; }
            public double LabourHr { get; set; } = 0;
            public DateTime CreatedDateTime { get; set; } = DateTime.Now;
            public DateTime? UpdatedDateTime { get; set; }


        }

        public async Task<IActionResult> OnPostSaveJobCardXXAsync([FromBody] List<JobCardInputModel> model)
        {
            if (model == null || model.Count == 0)
            {
                return BadRequest(new { success = false, message = "No job card data received." });
            }

            var username = HttpContext.Session.GetString("Username");

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            // 1. Update Status of the complaint in CC_Complaints table to 'Close' for each JobNo in the model
            const string updateStatusSql = @"
                    UPDATE dbo.CC_Complaints
                    SET [Status] = 'Close'
                    WHERE [TicketNo] = @JobNo;";

            // 2. Insert each job card row into dbo.JobCard
            const string insertSql = @"
                    INSERT INTO dbo.JobCard
                        ([JobNo], [ReceivedDateTime], [ServiceCenterName], [ComplainType], [CustomerType], [CustomerName],
                         [Address], [CustomerMobile], [CustomerMobileAlt], [Brand], [Segment], [Model], [Barcode], [DealerCode],
                         [DealerName], [DealerAddress], [DealerContactNumber], [WarrantyStatus], [DisplayProduct],
                         [ProductionDate], [FactoryWarehouseDeliveryDate], [SalesDate], [WarrantyCardSalesDate], [CustomerProblem],
                         [ServiceEngineerAssignDate], [TechnicianID], [TechnicianName], [ProblematicPCBBarcode], [TechnicianFoundProblem],
                         [TechnicianSolution], [ReplacementBatteryBarcode], [TechnicianRemarks], [ServiceCharge], [PartsCharge],
                         [TakenAmount], [HAPSBillNumber], [FaultyType], [JobStatus], [ServiceType], [JobCompletedDate],
                         [DeliveryDateTime], [TransportType], [CourierIdentificationRecv], [CourierIdentificationDelv], [ReceiverID],
                         [ReceiverName], [LabourHr], [CreatedDateTime], [UpdatedDateTime])
                    VALUES
                        (@JobNo, @ReceivedDateTime, @ServiceCenterName, @ComplainType, @CustomerType, @CustomerName, @Address,
                         @CustomerMobile, @CustomerMobileAlt, @Brand, @Segment, @Model, @Barcode, @DealerCode, @DealerName,
                         @DealerAddress, @DealerContactNumber, @WarrantyStatus, @DisplayProduct, @ProductionDate,
                         @FactoryWarehouseDeliveryDate, @SalesDate, @WarrantyCardSalesDate, @CustomerProblem, @ServiceEngineerAssignDate,
                         @TechnicianID, @TechnicianName, @ProblematicPCBBarcode, @TechnicianFoundProblem, @TechnicianSolution,
                         @ReplacementBatteryBarcode, @TechnicianRemarks, @ServiceCharge, @PartsCharge, @TakenAmount, @HAPSBillNumber,
                         @FaultyType, @JobStatus, @ServiceType, @JobCompletedDate, @DeliveryDateTime, @TransportType,
                         @CourierIdentificationRecv, @CourierIdentificationDelv, @ReceiverID, @ReceiverName, @LabourHr,
                         @CreatedDateTime, @UpdatedDateTime)";

            try
            {
                foreach (var item in model)
                {
                    var receivedDate = item.ReceivedDateTime == default ? DateTime.Now : item.ReceivedDateTime;
                    var createdDate = item.CreatedDateTime == default ? DateTime.Now : item.CreatedDateTime;
                    var jobStatus = string.IsNullOrWhiteSpace(item.JobStatus) ? "In Progress" : item.JobStatus;
                    var receiverId = string.IsNullOrWhiteSpace(item.ReceiverID) ? username : item.ReceiverID;

                    // Update CC_Complaints status when JobNo / TicketNo is provided
                    if (!string.IsNullOrWhiteSpace(item.JobNo))
                    {
                        await using var updateCmd = new SqlCommand(updateStatusSql, conn, tx);
                        updateCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = item.JobNo.Trim();
                        await updateCmd.ExecuteNonQueryAsync();
                    }

                    // Insert into dbo.JobCard
                    await using var cmd = new SqlCommand(insertSql, conn, tx);

                    cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = (object?)item.JobNo ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceivedDateTime", SqlDbType.DateTime).Value = receivedDate;
                    cmd.Parameters.Add("@ServiceCenterName", SqlDbType.NVarChar, 150).Value = (object?)item.ServiceCenterName ?? DBNull.Value;
                    cmd.Parameters.Add("@ComplainType", SqlDbType.NVarChar, 100).Value = (object?)item.ComplainType ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerType", SqlDbType.NVarChar, 50).Value = (object?)item.CustomerType ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = (object?)item.CustomerName ?? DBNull.Value;
                    cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = (object?)item.Address ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobile", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobile ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobileAlt", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobileAlt ?? DBNull.Value;
                    cmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value = (object?)item.Brand ?? DBNull.Value;
                    cmd.Parameters.Add("@Segment", SqlDbType.NVarChar, 100).Value = (object?)item.Segment ?? DBNull.Value;
                    cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 100).Value = (object?)item.Model ?? DBNull.Value;
                    cmd.Parameters.Add("@Barcode", SqlDbType.VarChar, 100).Value = (object?)item.Barcode ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerCode", SqlDbType.VarChar, 50).Value = (object?)item.DealerCode ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar, 150).Value = (object?)item.DealerName ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerAddress", SqlDbType.NVarChar, 300).Value = (object?)item.DealerAddress ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerContactNumber", SqlDbType.VarChar, 30).Value = (object?)item.DealerContactNumber ?? DBNull.Value;
                    cmd.Parameters.Add("@WarrantyStatus", SqlDbType.VarChar, 50).Value = (object?)item.WarrantyStatus ?? DBNull.Value;
                    cmd.Parameters.Add("@DisplayProduct", SqlDbType.NVarChar, 150).Value = (object?)item.DisplayProduct ?? DBNull.Value;
                    cmd.Parameters.Add("@ProductionDate", SqlDbType.DateTime).Value = (object?)item.ProductionDate ?? DBNull.Value;
                    cmd.Parameters.Add("@FactoryWarehouseDeliveryDate", SqlDbType.DateTime).Value = (object?)item.FactoryWarehouseDeliveryDate ?? DBNull.Value;
                    cmd.Parameters.Add("@SalesDate", SqlDbType.DateTime).Value = (object?)item.SalesDate ?? DBNull.Value;
                    cmd.Parameters.Add("@WarrantyCardSalesDate", SqlDbType.DateTime).Value = (object?)item.WarrantyCardSalesDate ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerProblem", SqlDbType.NVarChar, 1000).Value = (object?)item.CustomerProblem ?? DBNull.Value;
                    cmd.Parameters.Add("@ServiceEngineerAssignDate", SqlDbType.DateTime).Value = (object?)item.ServiceEngineerAssignDate ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianID", SqlDbType.VarChar, 30).Value = (object?)item.TechnicianID ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianName", SqlDbType.NVarChar, 150).Value = (object?)item.TechnicianName ?? DBNull.Value;
                    cmd.Parameters.Add("@ProblematicPCBBarcode", SqlDbType.VarChar, 100).Value = (object?)item.ProblematicPCBBarcode ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianFoundProblem", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianFoundProblem ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianSolution", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianSolution ?? DBNull.Value;
                    cmd.Parameters.Add("@ReplacementBatteryBarcode", SqlDbType.VarChar, 100).Value = (object?)item.ReplacementBatteryBarcode ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianRemarks", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianRemarks ?? DBNull.Value;

                    var pServiceCharge = cmd.Parameters.Add("@ServiceCharge", SqlDbType.Decimal);
                    pServiceCharge.Precision = 18;
                    pServiceCharge.Scale = 2;
                    pServiceCharge.Value = item.ServiceCharge;

                    var pPartsCharge = cmd.Parameters.Add("@PartsCharge", SqlDbType.Decimal);
                    pPartsCharge.Precision = 18;
                    pPartsCharge.Scale = 2;
                    pPartsCharge.Value = item.PartsCharge;

                    var pTakenAmount = cmd.Parameters.Add("@TakenAmount", SqlDbType.Decimal);
                    pTakenAmount.Precision = 18;
                    pTakenAmount.Scale = 2;
                    pTakenAmount.Value = item.TakenAmount;

                    cmd.Parameters.Add("@HAPSBillNumber", SqlDbType.VarChar, 50).Value = (object?)item.HAPSBillNumber ?? DBNull.Value;
                    cmd.Parameters.Add("@FaultyType", SqlDbType.NVarChar, 100).Value = (object?)item.FaultyType ?? DBNull.Value;
                    cmd.Parameters.Add("@JobStatus", SqlDbType.VarChar, 50).Value = jobStatus;
                    cmd.Parameters.Add("@ServiceType", SqlDbType.VarChar, 50).Value = (object?)item.ServiceType ?? DBNull.Value;
                    cmd.Parameters.Add("@JobCompletedDate", SqlDbType.DateTime).Value = (object?)item.JobCompletedDate ?? DBNull.Value;
                    cmd.Parameters.Add("@DeliveryDateTime", SqlDbType.DateTime).Value = (object?)item.DeliveryDateTime ?? DBNull.Value;
                    cmd.Parameters.Add("@TransportType", SqlDbType.VarChar, 50).Value = (object?)item.TransportType ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationRecv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationRecv ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationDelv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationDelv ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverID", SqlDbType.VarChar, 30).Value = (object?)receiverId ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverName", SqlDbType.NVarChar, 150).Value = (object?)item.ReceiverName ?? DBNull.Value;
                    cmd.Parameters.Add("@LabourHr", SqlDbType.Float).Value = item.LabourHr;
                    cmd.Parameters.Add("@CreatedDateTime", SqlDbType.DateTime).Value = createdDate;
                    cmd.Parameters.Add("@UpdatedDateTime", SqlDbType.DateTime).Value = (object?)item.UpdatedDateTime ?? DBNull.Value;

                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, message = "Draft job card saved successfully!" });
            }
            catch (Exception ex)
            {
                try
                {
                    await tx.RollbackAsync();
                }
                catch
                {
                    // Ignore rollback errors if connection is already faulted
                }

                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }



        public async Task<IActionResult> OnPostSaveJobCardAsync([FromBody] List<JobCardInputModel> model)
        {
            if (model == null || model.Count == 0)
            {
                return BadRequest(new { success = false, message = "No job card data received." });
            }

            var username = HttpContext.Session.GetString("Username");

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            // 1. Check if JobNo already exists in dbo.JobCard
            const string checkExistsSql = @"
        SELECT COUNT(1)
        FROM dbo.JobCard
        WHERE [JobNo] = @JobNo;";

            // 2. Update Status of the complaint in CC_Complaints table to 'Close' for each JobNo in the model
            const string updateStatusSql = @"
        UPDATE dbo.CC_Complaints
        SET [Status] = 'Close'
        WHERE [TicketNo] = @JobNo;";

            // 3. Update existing JobCard row when JobNo exists (preserves CreatedDateTime)
            const string updateJobCardSql = @"
        UPDATE dbo.JobCard
        SET [ReceivedDateTime] = @ReceivedDateTime, [ServiceCenterName] = @ServiceCenterName, [ComplainType] = @ComplainType,
            [CustomerType] = @CustomerType, [CustomerName] = @CustomerName, [Address] = @Address,
            [CustomerMobile] = @CustomerMobile, [CustomerMobileAlt] = @CustomerMobileAlt, [Brand] = @Brand,
            [Segment] = @Segment, [Model] = @Model, [Barcode] = @Barcode, [DealerCode] = @DealerCode,
            [DealerName] = @DealerName, [DealerAddress] = @DealerAddress, [DealerContactNumber] = @DealerContactNumber,
            [WarrantyStatus] = @WarrantyStatus, [DisplayProduct] = @DisplayProduct, [ProductionDate] = @ProductionDate,
            [FactoryWarehouseDeliveryDate] = @FactoryWarehouseDeliveryDate, [SalesDate] = @SalesDate,
            [WarrantyCardSalesDate] = @WarrantyCardSalesDate, [CustomerProblem] = @CustomerProblem,
            [ServiceEngineerAssignDate] = @ServiceEngineerAssignDate, [TechnicianID] = @TechnicianID,
            [TechnicianName] = @TechnicianName, [ProblematicPCBBarcode] = @ProblematicPCBBarcode,
            [TechnicianFoundProblem] = @TechnicianFoundProblem, [TechnicianSolution] = @TechnicianSolution,
            [ReplacementBatteryBarcode] = @ReplacementBatteryBarcode, [TechnicianRemarks] = @TechnicianRemarks,
            [ServiceCharge] = @ServiceCharge, [PartsCharge] = @PartsCharge, [TakenAmount] = @TakenAmount,
            [HAPSBillNumber] = @HAPSBillNumber, [FaultyType] = @FaultyType, [JobStatus] = @JobStatus,
            [ServiceType] = @ServiceType, [JobCompletedDate] = @JobCompletedDate, [DeliveryDateTime] = @DeliveryDateTime,
            [TransportType] = @TransportType, [CourierIdentificationRecv] = @CourierIdentificationRecv,
            [CourierIdentificationDelv] = @CourierIdentificationDelv, [ReceiverID] = @ReceiverID,
            [ReceiverName] = @ReceiverName, [LabourHr] = @LabourHr, [UpdatedDateTime] = @UpdatedDateTime
        WHERE [JobNo] = @JobNo;";

            // 4. Insert new JobCard row when JobNo does not exist
            const string insertSql = @"
        INSERT INTO dbo.JobCard
            ([JobNo], [ReceivedDateTime], [ServiceCenterName], [ComplainType], [CustomerType], [CustomerName],
             [Address], [CustomerMobile], [CustomerMobileAlt], [Brand], [Segment], [Model], [Barcode], [DealerCode],
             [DealerName], [DealerAddress], [DealerContactNumber], [WarrantyStatus], [DisplayProduct],
             [ProductionDate], [FactoryWarehouseDeliveryDate], [SalesDate], [WarrantyCardSalesDate], [CustomerProblem],
             [ServiceEngineerAssignDate], [TechnicianID], [TechnicianName], [ProblematicPCBBarcode], [TechnicianFoundProblem],
             [TechnicianSolution], [ReplacementBatteryBarcode], [TechnicianRemarks], [ServiceCharge], [PartsCharge],
             [TakenAmount], [HAPSBillNumber], [FaultyType], [JobStatus], [ServiceType], [JobCompletedDate],
             [DeliveryDateTime], [TransportType], [CourierIdentificationRecv], [CourierIdentificationDelv], [ReceiverID],
             [ReceiverName], [LabourHr], [CreatedDateTime], [UpdatedDateTime])
        VALUES
            (@JobNo, @ReceivedDateTime, @ServiceCenterName, @ComplainType, @CustomerType, @CustomerName, @Address,
             @CustomerMobile, @CustomerMobileAlt, @Brand, @Segment, @Model, @Barcode, @DealerCode, @DealerName,
             @DealerAddress, @DealerContactNumber, @WarrantyStatus, @DisplayProduct, @ProductionDate,
             @FactoryWarehouseDeliveryDate, @SalesDate, @WarrantyCardSalesDate, @CustomerProblem, @ServiceEngineerAssignDate,
             @TechnicianID, @TechnicianName, @ProblematicPCBBarcode, @TechnicianFoundProblem, @TechnicianSolution,
             @ReplacementBatteryBarcode, @TechnicianRemarks, @ServiceCharge, @PartsCharge, @TakenAmount, @HAPSBillNumber,
             @FaultyType, @JobStatus, @ServiceType, @JobCompletedDate, @DeliveryDateTime, @TransportType,
             @CourierIdentificationRecv, @CourierIdentificationDelv, @ReceiverID, @ReceiverName, @LabourHr,
             @CreatedDateTime, @UpdatedDateTime)";

            try
            {
                foreach (var item in model)
                {
                    var jobNoTrimmed = item.JobNo?.Trim();
                    var receivedDate = item.ReceivedDateTime == default ? DateTime.Now : item.ReceivedDateTime;
                    var createdDate = item.CreatedDateTime == default ? DateTime.Now : item.CreatedDateTime;
                    var updatedDate = item.UpdatedDateTime ?? DateTime.Now;
                    var jobStatus = string.IsNullOrWhiteSpace(item.JobStatus) ? "In Progress" : item.JobStatus;
                    var receiverId = string.IsNullOrWhiteSpace(item.ReceiverID) ? username : item.ReceiverID;

                    // Update CC_Complaints status when JobNo / TicketNo is provided
                    if (!string.IsNullOrWhiteSpace(jobNoTrimmed))
                    {
                        await using var updateStatusCmd = new SqlCommand(updateStatusSql, conn, tx);
                        updateStatusCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNoTrimmed;
                        await updateStatusCmd.ExecuteNonQueryAsync();
                    }

                    // Check whether JobNo already exists in dbo.JobCard
                    bool exists = false;
                    if (!string.IsNullOrWhiteSpace(jobNoTrimmed))
                    {
                        await using var checkCmd = new SqlCommand(checkExistsSql, conn, tx);
                        checkCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNoTrimmed;
                        var countObj = await checkCmd.ExecuteScalarAsync();
                        exists = Convert.ToInt32(countObj) > 0;
                    }

                    await using var cmd = new SqlCommand(exists ? updateJobCardSql : insertSql, conn, tx);

                    cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = (object?)jobNoTrimmed ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceivedDateTime", SqlDbType.DateTime).Value = receivedDate;
                    cmd.Parameters.Add("@ServiceCenterName", SqlDbType.NVarChar, 150).Value = (object?)item.ServiceCenterName ?? DBNull.Value;
                    cmd.Parameters.Add("@ComplainType", SqlDbType.NVarChar, 100).Value = (object?)item.ComplainType ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerType", SqlDbType.NVarChar, 50).Value = (object?)item.CustomerType ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = (object?)item.CustomerName ?? DBNull.Value;
                    cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = (object?)item.Address ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobile", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobile ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobileAlt", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobileAlt ?? DBNull.Value;
                    cmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value = (object?)item.Brand ?? DBNull.Value;
                    cmd.Parameters.Add("@Segment", SqlDbType.NVarChar, 100).Value = (object?)item.Segment ?? DBNull.Value;
                    cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 100).Value = (object?)item.Model ?? DBNull.Value;
                    cmd.Parameters.Add("@Barcode", SqlDbType.VarChar, 100).Value = (object?)item.Barcode ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerCode", SqlDbType.VarChar, 50).Value = (object?)item.DealerCode ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar, 150).Value = (object?)item.DealerName ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerAddress", SqlDbType.NVarChar, 300).Value = (object?)item.DealerAddress ?? DBNull.Value;
                    cmd.Parameters.Add("@DealerContactNumber", SqlDbType.VarChar, 30).Value = (object?)item.DealerContactNumber ?? DBNull.Value;
                    cmd.Parameters.Add("@WarrantyStatus", SqlDbType.VarChar, 50).Value = (object?)item.WarrantyStatus ?? DBNull.Value;
                    cmd.Parameters.Add("@DisplayProduct", SqlDbType.NVarChar, 150).Value = (object?)item.DisplayProduct ?? DBNull.Value;
                    cmd.Parameters.Add("@ProductionDate", SqlDbType.DateTime).Value = (object?)item.ProductionDate ?? DBNull.Value;
                    cmd.Parameters.Add("@FactoryWarehouseDeliveryDate", SqlDbType.DateTime).Value = (object?)item.FactoryWarehouseDeliveryDate ?? DBNull.Value;
                    cmd.Parameters.Add("@SalesDate", SqlDbType.DateTime).Value = (object?)item.SalesDate ?? DBNull.Value;
                    cmd.Parameters.Add("@WarrantyCardSalesDate", SqlDbType.DateTime).Value = (object?)item.WarrantyCardSalesDate ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerProblem", SqlDbType.NVarChar, 1000).Value = (object?)item.CustomerProblem ?? DBNull.Value;
                    cmd.Parameters.Add("@ServiceEngineerAssignDate", SqlDbType.DateTime).Value = (object?)item.ServiceEngineerAssignDate ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianID", SqlDbType.VarChar, 30).Value = (object?)item.TechnicianID ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianName", SqlDbType.NVarChar, 150).Value = (object?)item.TechnicianName ?? DBNull.Value;
                    cmd.Parameters.Add("@ProblematicPCBBarcode", SqlDbType.VarChar, 100).Value = (object?)item.ProblematicPCBBarcode ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianFoundProblem", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianFoundProblem ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianSolution", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianSolution ?? DBNull.Value;
                    cmd.Parameters.Add("@ReplacementBatteryBarcode", SqlDbType.VarChar, 100).Value = (object?)item.ReplacementBatteryBarcode ?? DBNull.Value;
                    cmd.Parameters.Add("@TechnicianRemarks", SqlDbType.NVarChar, 1000).Value = (object?)item.TechnicianRemarks ?? DBNull.Value;

                    var pServiceCharge = cmd.Parameters.Add("@ServiceCharge", SqlDbType.Decimal);
                    pServiceCharge.Precision = 18;
                    pServiceCharge.Scale = 2;
                    pServiceCharge.Value = item.ServiceCharge;

                    var pPartsCharge = cmd.Parameters.Add("@PartsCharge", SqlDbType.Decimal);
                    pPartsCharge.Precision = 18;
                    pPartsCharge.Scale = 2;
                    pPartsCharge.Value = item.PartsCharge;

                    var pTakenAmount = cmd.Parameters.Add("@TakenAmount", SqlDbType.Decimal);
                    pTakenAmount.Precision = 18;
                    pTakenAmount.Scale = 2;
                    pTakenAmount.Value = item.TakenAmount;

                    cmd.Parameters.Add("@HAPSBillNumber", SqlDbType.VarChar, 50).Value = (object?)item.HAPSBillNumber ?? DBNull.Value;
                    cmd.Parameters.Add("@FaultyType", SqlDbType.NVarChar, 100).Value = (object?)item.FaultyType ?? DBNull.Value;
                    cmd.Parameters.Add("@JobStatus", SqlDbType.VarChar, 50).Value = jobStatus;
                    cmd.Parameters.Add("@ServiceType", SqlDbType.VarChar, 50).Value = (object?)item.ServiceType ?? DBNull.Value;
                    cmd.Parameters.Add("@JobCompletedDate", SqlDbType.DateTime).Value = (object?)item.JobCompletedDate ?? DBNull.Value;
                    cmd.Parameters.Add("@DeliveryDateTime", SqlDbType.DateTime).Value = (object?)item.DeliveryDateTime ?? DBNull.Value;
                    cmd.Parameters.Add("@TransportType", SqlDbType.VarChar, 50).Value = (object?)item.TransportType ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationRecv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationRecv ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationDelv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationDelv ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverID", SqlDbType.VarChar, 30).Value = (object?)receiverId ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverName", SqlDbType.NVarChar, 150).Value = (object?)item.ReceiverName ?? DBNull.Value;
                    cmd.Parameters.Add("@LabourHr", SqlDbType.Float).Value = item.LabourHr;

                    if (exists)
                    {
                        cmd.Parameters.Add("@UpdatedDateTime", SqlDbType.DateTime).Value = updatedDate;
                    }
                    else
                    {
                        cmd.Parameters.Add("@CreatedDateTime", SqlDbType.DateTime).Value = createdDate;
                        cmd.Parameters.Add("@UpdatedDateTime", SqlDbType.DateTime).Value = (object?)item.UpdatedDateTime ?? DBNull.Value;
                    }

                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, message = "Job card saved successfully!" });
            }
            catch (Exception ex)
            {
                try
                {
                    await tx.RollbackAsync();
                }
                catch
                {
                    // Ignore rollback errors if connection is already faulted
                }

                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }







        public async Task<IActionResult> OnGetJobCardInfoAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
                return BadRequest(new { message = "JobNo is required." });

            var list = await LoadJobCardInfoAsync(jobNo);
            var jobCard = list.FirstOrDefault();

            if (jobCard == null)
                return NotFound(new { message = "Job card info not found." });

            return new JsonResult(jobCard);
        }

        public async Task<List<JobCardInputModel>> LoadJobCardInfoAsync(string jobNo)
        {
            var jobCardInfoList = new List<JobCardInputModel>();

            const string query = @"
                   SELECT     JobNo, ReceivedDateTime, ServiceCenterName, ComplainType, CustomerType, CustomerName, Address, CustomerMobile, CustomerMobileAlt, Brand, Segment, Model, Barcode, DealerCode, 
              DealerName, DealerAddress, DealerContactNumber, WarrantyStatus, DisplayProduct, ProductionDate, FactoryWarehouseDeliveryDate, SalesDate, WarrantyCardSalesDate, CustomerProblem, 
              ServiceEngineerAssignDate, TechnicianID, TechnicianName, ProblematicPCBBarcode, TechnicianFoundProblem, TechnicianSolution, ReplacementBatteryBarcode, TechnicianRemarks, 
              ServiceCharge, PartsCharge, TakenAmount, HAPSBillNumber, FaultyType, JobStatus, ServiceType, JobCompletedDate, DeliveryDateTime, TransportType, CourierIdentificationRecv, 
              CourierIdentificationDelv, ReceiverID, ReceiverName, LabourHr, CreatedDateTime, UpdatedDateTime
              FROM         dbo.JobCard
              WHERE     (JobNo = @JobNo)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@JobNo", jobNo);
            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                jobCardInfoList.Add(new JobCardInputModel
                {
                    JobNo = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ReceivedDateTime = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1),
                    ServiceCenterName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    ComplainType = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    CustomerType = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    CustomerName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Address = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                    CustomerMobile = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                    CustomerMobileAlt = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                    Brand = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                    Segment = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                    Model = reader.IsDBNull(11) ? string.Empty : reader.GetString(11),
                    Barcode = reader.IsDBNull(12) ? string.Empty : reader.GetString(12),
                    DealerCode = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
                    DealerName = reader.IsDBNull(14) ? string.Empty : reader.GetString(14),
                    DealerAddress = reader.IsDBNull(15) ? string.Empty : reader.GetString(15),
                    DealerContactNumber = reader.IsDBNull(16) ? string.Empty : reader.GetString(16),
                    WarrantyStatus = reader.IsDBNull(17) ? string.Empty : reader.GetString(17),
                    DisplayProduct = reader.IsDBNull(18) ? string.Empty : reader.GetString(18),
                    ProductionDate = reader.IsDBNull(19) ? (DateTime?)null : reader.GetDateTime(19),
                    FactoryWarehouseDeliveryDate = reader.IsDBNull(20) ? (DateTime?)null : reader.GetDateTime(20),
                    SalesDate = reader.IsDBNull(21) ? (DateTime?)null : reader.GetDateTime(21),
                    WarrantyCardSalesDate = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                    CustomerProblem = reader.IsDBNull(23) ? string.Empty : reader.GetString(23),
                    ServiceEngineerAssignDate = reader.IsDBNull(24) ? (DateTime?)null : reader.GetDateTime(24),
                    TechnicianID = reader.IsDBNull(25) ? string.Empty : reader.GetString(25),
                    TechnicianName = reader.IsDBNull(26) ? string.Empty : reader.GetString(26),
                    ProblematicPCBBarcode = reader.IsDBNull(27) ? string.Empty : reader.GetString(27),
                    TechnicianFoundProblem = reader.IsDBNull(28) ? string.Empty : reader.GetString(28),
                    TechnicianSolution = reader.IsDBNull(29) ? string.Empty : reader.GetString(29),
                    ReplacementBatteryBarcode = reader.IsDBNull(30) ? string.Empty : reader.GetString(30),
                    TechnicianRemarks = reader.IsDBNull(31) ? string.Empty : reader.GetString(31),
                    ServiceCharge = reader.IsDBNull(32) ? 0m : reader.GetDecimal(32),
                    PartsCharge = reader.IsDBNull(33) ? 0m : reader.GetDecimal(33),
                    TakenAmount = reader.IsDBNull(34) ? 0m : reader.GetDecimal(34),
                    HAPSBillNumber = reader.IsDBNull(35) ? string.Empty : reader.GetString(35),
                    FaultyType = reader.IsDBNull(36) ? string.Empty : reader.GetString(36),
                    JobStatus = reader.IsDBNull(37) ? string.Empty : reader.GetString(37),
                    ServiceType = reader.IsDBNull(38) ? string.Empty : reader.GetString(38),
                    JobCompletedDate = reader.IsDBNull(39) ? (DateTime?)null : reader.GetDateTime(39),
                    DeliveryDateTime = reader.IsDBNull(40) ? (DateTime?)null : reader.GetDateTime(40),
                    TransportType = reader.IsDBNull(41) ? string.Empty : reader.GetString(41),
                    CourierIdentificationRecv = reader.IsDBNull(42) ? string.Empty : reader.GetString(42),
                    CourierIdentificationDelv = reader.IsDBNull(43) ? string.Empty : reader.GetString(43),
                    ReceiverID = reader.IsDBNull(44) ? string.Empty : reader.GetString(44),
                    ReceiverName = reader.IsDBNull(45) ? string.Empty : reader.GetString(45),
                    LabourHr = reader.IsDBNull(46) ? 0d : Convert.ToDouble(reader.GetValue(46)),
                    CreatedDateTime = reader.IsDBNull(47) ? DateTime.MinValue : reader.GetDateTime(47),
                    UpdatedDateTime = reader.IsDBNull(48) ? (DateTime?)null : reader.GetDateTime(48)
                });
            }

            return jobCardInfoList;
        }




        public class SparePartItemDto
        {
            public string JobNo { get; set; } = string.Empty;
            public string PartsCode { get; set; } = string.Empty;
            public string UsedSpareParts { get; set; } = string.Empty;
            public decimal Quantity { get; set; } = 1;
            public string? Remarks { get; set; }
            public decimal UnitPrice { get; set; } = 0;
        }


        public async Task<IActionResult> OnPostSaveSparePartsAsync()
        {
            List<SparePartItemDto>? items;

            using (var reader = new StreamReader(Request.Body))
            {
                var json = await reader.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(json))
                {
                    return BadRequest(new { message = "No spare parts payload received." });
                }

                items = JsonSerializer.Deserialize<List<SparePartItemDto>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }

            if (items == null || items.Count == 0)
            {
                return new JsonResult(new
                {
                    success = true,
                    count = 0,
                    message = "No spare parts to save."
                });
            }

            // Basic validation
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.JobNo) ||
                    string.IsNullOrWhiteSpace(item.PartsCode) ||
                    string.IsNullOrWhiteSpace(item.UsedSpareParts) ||
                    item.Quantity <= 0)
                {
                    return BadRequest(new { message = "Invalid spare part row data (JobNo, PartsCode, UsedSpareParts, and Quantity > 0 are required)." });
                }
            }

            const string deleteExistingSql = @"
                DELETE FROM [dbo].[JobCardSparePart]
                WHERE [JobNo] = @JobNo;";

            const string insertSql = @"
                INSERT INTO [dbo].[JobCardSparePart]
                (
                    [JobNo],
                    [PartsCode],
                    [UsedSpareParts],
                    [Quantity],
                    [Remarks],
                    [UnitPrice]
                )
                VALUES
                (
                    @JobNo,
                    @PartsCode,
                    @UsedSpareParts,
                    @Quantity,
                    @Remarks,
                    @UnitPrice
                );";

            await using var connection = (SqlConnection)CreateConnection();
            await connection.OpenAsync();

            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                // Replace existing draft spare parts for this JobNo to avoid duplicates on re-save
                var distinctJobNos = items
                    .Select(x => x.JobNo.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (var jNo in distinctJobNos)
                {
                    await using var deleteCmd = new SqlCommand(deleteExistingSql, connection, transaction);
                    deleteCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jNo;
                    await deleteCmd.ExecuteNonQueryAsync();
                }

                foreach (var item in items)
                {
                    await using var insertCmd = new SqlCommand(insertSql, connection, transaction);

                    insertCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = item.JobNo.Trim();
                    insertCmd.Parameters.Add("@PartsCode", SqlDbType.VarChar, 50).Value = item.PartsCode.Trim();
                    insertCmd.Parameters.Add("@UsedSpareParts", SqlDbType.NVarChar, 200).Value = item.UsedSpareParts.Trim();

                    var qtyParam = insertCmd.Parameters.Add("@Quantity", SqlDbType.Decimal);
                    qtyParam.Precision = 18;
                    qtyParam.Scale = 3;
                    qtyParam.Value = item.Quantity;

                    insertCmd.Parameters.Add("@Remarks", SqlDbType.NVarChar, 50).Value =
                        string.IsNullOrWhiteSpace(item.Remarks) ? DBNull.Value : item.Remarks.Trim();

                    var priceParam = insertCmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal);
                    priceParam.Precision = 18;
                    priceParam.Scale = 2;
                    priceParam.Value = item.UnitPrice;

                    await insertCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                return new JsonResult(new
                {
                    success = true,
                    count = items.Count,
                    message = "Spare parts saved successfully."
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Database error saving spare parts: " + ex.Message });
            }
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

            // Replace _connectionString with your actual connection string or _db.Database.GetDbConnection()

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
