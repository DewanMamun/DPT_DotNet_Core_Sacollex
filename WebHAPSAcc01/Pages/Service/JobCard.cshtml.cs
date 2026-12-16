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


        public string? JobRefNumber { get; set; }
        public async Task OnGetAsync(DateTime jobDate, string? jobNo)
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;


            if (!string.IsNullOrEmpty(jobNo))
            {
                jobcardInfoList = await LoadJobCardInfoAsync(jobNo);
            }

            if (jobDate == DateTime.MinValue)
            {
                jobDate = DateTime.Now;
            }

            branchList = await LoadBranchesAsync();
            PendingJobList = await LoadPendingJobAsync();
            JobRefNumber = await GetLastJobRefNumberAsync(jobDate);
            myComplainCategories = await LoadComplainCategoriesAsync();
            TechnicianList = await LoadTechniciansAsync();
            sparePartsList = await LoadSparePartsAsync();

            jobSparesSalesAccList = await LoadjobSparesSalesAccAsync();
            jobWorkshopDisAccList = await LoadjobWorkshopDisAccAsync();
            jobWorkshopVATAccList = await LoadjobWorkshopVATAccAsync();
            jobWorkshopCashBankAccList = await LoadjobWorkshopCashBankAccAsync();
            jobWarrantyExpAccList = await LoadjobWarrantyExpAccAsync();
            jobWorkshopSalesLabourAccList = await LoadjobWorkshopSalesLabourAccAsync();
            jobWorkshopCardChargesAccList = await LoadjobWorkshopCardChargesAccAsync();

            StatusReasonList = await LoadStatusReasonsAsync();
        }

        // GET: /CallCenter/AgentConsole?handler=SearchCustomerMobile&mobile=09
        public async Task<JsonResult> OnGetSearchCustomerMobileAsync(string? mobile, CancellationToken cancellationToken = default)
        {
            string digitsOnly = new string((mobile ?? string.Empty).Where(char.IsDigit).ToArray());

            if (digitsOnly.Length < 4)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Please enter at least 4 digits to search."
                });
            }

            string escapedTerm = digitsOnly
                .Replace(@"\", @"\\")
                .Replace("%", @"\%")
                .Replace("_", @"\_")
                .Replace("[", @"\[");

            string likePattern = $"%{escapedTerm}%";

            const string sql = @"
        SELECT TOP (10)
            CustomerName,
            Address,
            CustomerMobile,
            CustomerMobileAlt
        FROM dbo.JobCard
        WHERE CustomerMobile IS NOT NULL
          AND CustomerMobile LIKE @MobilePattern ESCAPE '\'
        ORDER BY CustomerMobile;";

            var customers = new List<object>();

            try
            {
                await using var connection = (SqlConnection)CreateConnection();
                await using var command = new SqlCommand(sql, connection);

                command.Parameters.Add("@MobilePattern", SqlDbType.NVarChar, 60).Value = likePattern;

                await connection.OpenAsync(cancellationToken);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                int nameOrd = reader.GetOrdinal("CustomerName");
                int addrOrd = reader.GetOrdinal("Address");
                int mobOrd = reader.GetOrdinal("CustomerMobile");
                int altOrd = reader.GetOrdinal("CustomerMobileAlt");

                while (await reader.ReadAsync(cancellationToken))
                {
                    customers.Add(new
                    {
                        customerName = ReadTrimmedString(reader, nameOrd),
                        address = ReadTrimmedString(reader, addrOrd),
                        customerMobile = ReadTrimmedString(reader, mobOrd),
                        customerMobileAlt = ReadTrimmedString(reader, altOrd)
                    });
                }

                return new JsonResult(new
                {
                    success = true,
                    count = customers.Count,
                    customers
                });
            }
            catch (Exception ex)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Error searching customer mobile numbers.",
                    detail = ex.Message
                })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }

        private static string ReadTrimmedString(SqlDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return string.Empty;
            }

            return Convert.ToString(reader.GetValue(ordinal))?.Trim() ?? string.Empty;
        }

        private async Task<string> GetLastJobRefNumberAsync(DateTime jobDate)
        {
            // Generate next sequential job number: JOB-2026/11-002
            string prefix = $"JOB-{jobDate:yyyy/MM}-";

            const string query = @"SELECT ISNULL(MAX(CAST(RIGHT(JobNo, 3) AS INT)), 0) + 1
                           FROM dbo.JobCard WITH (UPDLOCK, HOLDLOCK)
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



        public List<BranchModel> branchList { get; set; } = new();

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
            public string JobNo { get; set; } = string.Empty;
            public string PrimaryPhone { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string ProductName { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        public async Task<List<PendingJob>> LoadPendingJobAsync(CancellationToken cancellationToken = default)
        {
            var pendingJobs = new List<PendingJob>();

            const string query = @"
        SELECT TOP (100)
            JobNo,
            CustomerMobile AS PrimaryPhone,
            CustomerName,
            Brand AS ProductName,
            Barcode AS SerialNumber,
            JobStatus AS Status
        FROM dbo.JobCard
        WHERE JobStatus = 'Open'
        ORDER BY JobNo;";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync(cancellationToken);
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);

            int jobNoOrd = reader.GetOrdinal("JobNo");
            int phoneOrd = reader.GetOrdinal("PrimaryPhone");
            int customerNameOrd = reader.GetOrdinal("CustomerName");
            int productNameOrd = reader.GetOrdinal("ProductName");
            int serialNumberOrd = reader.GetOrdinal("SerialNumber");
            int statusOrd = reader.GetOrdinal("Status");

            while (await reader.ReadAsync(cancellationToken))
            {
                pendingJobs.Add(new PendingJob
                {
                    JobNo = reader.IsDBNull(jobNoOrd) ? string.Empty : reader[jobNoOrd]?.ToString() ?? string.Empty,
                    PrimaryPhone = reader.IsDBNull(phoneOrd) ? string.Empty : reader[phoneOrd]?.ToString() ?? string.Empty,
                    CustomerName = reader.IsDBNull(customerNameOrd) ? string.Empty : reader[customerNameOrd]?.ToString() ?? string.Empty,
                    ProductName = reader.IsDBNull(productNameOrd) ? string.Empty : reader[productNameOrd]?.ToString() ?? string.Empty,
                    SerialNumber = reader.IsDBNull(serialNumberOrd) ? string.Empty : reader[serialNumberOrd]?.ToString() ?? string.Empty,
                    Status = reader.IsDBNull(statusOrd) ? string.Empty : reader[statusOrd]?.ToString() ?? string.Empty
                });
            }

            return pendingJobs;
        }




        public List<ComplainCategories> myComplainCategories { get; set; } = new();

        public class ComplainCategories
        {
            public string ComplainTypeCode { get; set; }
            public string ComplainTypeName { get; set; } = string.Empty;
        }

        public async Task<List<ComplainCategories>> LoadComplainCategoriesAsync()
        {
            var categories = new List<ComplainCategories>();

            const string query = @"
                                SELECT     TOP (100) PERCENT ComplainTypeCode, ComplainTypeName
                                FROM         dbo.JobCardComplainType
                                WHERE     (IsActive = 1)
                                ORDER BY ComplainTypeCode";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                categories.Add(new ComplainCategories
                {
                    ComplainTypeCode = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ComplainTypeName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return categories;
        }







        public List<Technician> TechnicianList { get; set; } = new();

        public class Technician
        {
            public string TechnicianID { get; set; } = string.Empty;
            public string TechnicianName { get; set; } = string.Empty;
        }

        private async Task<List<Technician>> LoadTechniciansAsync()
        {
            var technicians = new List<Technician>();


            string query;
            query = @"
                            SELECT     TOP (100) PERCENT TechnicianID, TechnicianName
                FROM         dbo.JobCardTechnician
                ORDER BY TechnicianID";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);



            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicians.Add(new Technician
                {
                    TechnicianID = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    TechnicianName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return technicians;
        }



        public class UpdateBarcodeRequest
        {
            public string? JobNo { get; set; }
            public string Barcode { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnPostUpdateBarcodeAsync([FromBody] List<UpdateBarcodeRequest> model)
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
                                UPDATE JobCard
                                SET Barcode = @Barcode
                                WHERE JobNo = @JobNo;";

                int updatedCount = 0;

                foreach (var item in model)
                {
                    if (string.IsNullOrWhiteSpace(item.JobNo) || string.IsNullOrWhiteSpace(item.Barcode))
                        continue;

                    await using var cmd = new SqlCommand(query, conn, transaction);
                    cmd.Parameters.Add("@JobNo", System.Data.SqlDbType.NVarChar, 100).Value = item.JobNo;
                    cmd.Parameters.Add("@Barcode", System.Data.SqlDbType.NVarChar, 100).Value = item.Barcode.Trim();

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



        public class JobCardInputModel
        {
            // Job & Service Center Info
            public string JobNo { get; set; } = string.Empty;
            public DateTime? ReceivedDateTime { get; set; } = DateTime.Now;
            public int? BrID { get; set; } = 0;
            public string ServiceCenterName { get; set; } = string.Empty;
            public string ServiceLocationType { get; set; } = string.Empty;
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
            public string? JobStatus { get; set; }
            public string? StatusReason { get; set; }
            public DateTime? JobCompletedDate { get; set; }
            public DateTime? DeliveryDateTime { get; set; }
            public string? TransportType { get; set; }
            public string? CourierIdentificationRecv { get; set; }
            public string? CourierIdentificationDelv { get; set; }
            public string? ReceiverID { get; set; }
            public string? ReceiverName { get; set; }
            public string? ProductSource { get; set; }
            public DateTime CreatedDateTime { get; set; } = DateTime.Now;
            public DateTime? UpdatedDateTime { get; set; }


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
        SET [ReceivedDateTime] = @ReceivedDateTime,[BrID] = @BrID, [ServiceCenterName] = @ServiceCenterName,[ServiceLocationType] = @ServiceLocationType, [ComplainType] = @ComplainType,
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
            [StatusReason] = @StatusReason,[JobCompletedDate] = @JobCompletedDate, [DeliveryDateTime] = @DeliveryDateTime,
            [TransportType] = @TransportType, [CourierIdentificationRecv] = @CourierIdentificationRecv,
            [CourierIdentificationDelv] = @CourierIdentificationDelv, [ReceiverID] = @ReceiverID,
            [ReceiverName] = @ReceiverName,[ProductSource] = @ProductSource, [UpdatedDateTime] = @UpdatedDateTime
        WHERE [JobNo] = @JobNo;";

            // 4. Insert new JobCard row when JobNo does not exist
            const string insertSql = @"
        INSERT INTO dbo.JobCard
            ([JobNo], [ReceivedDateTime], [BrID], [ServiceCenterName], [ServiceLocationType], [ComplainType], [CustomerType], [CustomerName],
             [Address], [CustomerMobile], [CustomerMobileAlt], [Brand], [Segment], [Model], [Barcode], [DealerCode],
             [DealerName], [DealerAddress], [DealerContactNumber], [WarrantyStatus], [DisplayProduct],
             [ProductionDate], [FactoryWarehouseDeliveryDate], [SalesDate], [WarrantyCardSalesDate], [CustomerProblem],
             [ServiceEngineerAssignDate], [TechnicianID], [TechnicianName], [ProblematicPCBBarcode], [TechnicianFoundProblem],
             [TechnicianSolution], [ReplacementBatteryBarcode], [TechnicianRemarks], [ServiceCharge], [PartsCharge],
             [TakenAmount], [HAPSBillNumber], [FaultyType], [JobStatus], [StatusReason], [JobCompletedDate],
             [DeliveryDateTime], [TransportType], [CourierIdentificationRecv], [CourierIdentificationDelv], [ReceiverID],
             [ReceiverName], [ProductSource], [CreatedDateTime], [UpdatedDateTime])
        VALUES
            (@JobNo, @ReceivedDateTime, @BrID, @ServiceCenterName, @ServiceLocationType, @ComplainType, @CustomerType, @CustomerName, @Address,
             @CustomerMobile, @CustomerMobileAlt, @Brand, @Segment, @Model, @Barcode, @DealerCode, @DealerName,
             @DealerAddress, @DealerContactNumber, @WarrantyStatus, @DisplayProduct, @ProductionDate,
             @FactoryWarehouseDeliveryDate, @SalesDate, @WarrantyCardSalesDate, @CustomerProblem, @ServiceEngineerAssignDate,
             @TechnicianID, @TechnicianName, @ProblematicPCBBarcode, @TechnicianFoundProblem, @TechnicianSolution,
             @ReplacementBatteryBarcode, @TechnicianRemarks, @ServiceCharge, @PartsCharge, @TakenAmount, @HAPSBillNumber,
             @FaultyType, @JobStatus, @StatusReason, @JobCompletedDate, @DeliveryDateTime, @TransportType,
             @CourierIdentificationRecv, @CourierIdentificationDelv, @ReceiverID, @ReceiverName, @ProductSource,
             @CreatedDateTime, @UpdatedDateTime)";

            try
            {
                foreach (var item in model)
                {
                    var jobNoTrimmed = item.JobNo?.Trim();
                    var receivedDate = item.ReceivedDateTime == default ? DateTime.Now : item.ReceivedDateTime;
                    var createdDate = item.CreatedDateTime == default ? DateTime.Now : item.CreatedDateTime;
                    var updatedDate = item.UpdatedDateTime ?? DateTime.Now;
                    var jobStatus = item.JobStatus?.Trim();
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
                    cmd.Parameters.Add("@BrID", SqlDbType.Int).Value = (object?)item.BrID ?? DBNull.Value;
                    cmd.Parameters.Add("@ServiceCenterName", SqlDbType.NVarChar, 150).Value = (object?)item.ServiceCenterName ?? DBNull.Value;
                    cmd.Parameters.Add("@ServiceLocationType", SqlDbType.NVarChar, 100).Value = (object?)item.ServiceLocationType ?? DBNull.Value;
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
                    cmd.Parameters.Add("@StatusReason", SqlDbType.VarChar, 50).Value = (object?)item.StatusReason ?? DBNull.Value;
                    cmd.Parameters.Add("@JobCompletedDate", SqlDbType.DateTime).Value = (object?)item.JobCompletedDate ?? DBNull.Value;
                    cmd.Parameters.Add("@DeliveryDateTime", SqlDbType.DateTime).Value = (object?)item.DeliveryDateTime ?? DBNull.Value;
                    cmd.Parameters.Add("@TransportType", SqlDbType.VarChar, 50).Value = (object?)item.TransportType ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationRecv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationRecv ?? DBNull.Value;
                    cmd.Parameters.Add("@CourierIdentificationDelv", SqlDbType.NVarChar, 200).Value = (object?)item.CourierIdentificationDelv ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverID", SqlDbType.VarChar, 30).Value = (object?)receiverId ?? DBNull.Value;
                    cmd.Parameters.Add("@ReceiverName", SqlDbType.NVarChar, 150).Value = (object?)item.ReceiverName ?? DBNull.Value;
                    cmd.Parameters.Add("@ProductSource", SqlDbType.NVarChar, 100).Value = (object?)item.ProductSource ?? DBNull.Value;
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


        public List<JobCardInputModel> jobcardInfoList { get; set; } = new();


        public async Task<List<JobCardInputModel>> LoadJobCardInfoAsync(string jobNo)
        {
            var jobCardInfoList = new List<JobCardInputModel>();

            const string query = @"
                   SELECT     dbo.JobCard.JobNo, dbo.JobCard.ReceivedDateTime, dbo.JobCard.BrID, dbo.JobCard.ServiceCenterName, dbo.JobCard.ServiceLocationType, dbo.JobCard.ComplainType, 
                      dbo.JobCard.CustomerType, dbo.JobCard.CustomerName, dbo.JobCard.Address, dbo.JobCard.CustomerMobile, dbo.JobCard.CustomerMobileAlt, dbo.JobCard.Brand, dbo.JobCard.Segment, 
                      dbo.JobCard.Model, dbo.JobCard.Barcode, dbo.JobCard.DealerCode, dbo.JobCard.DealerName, dbo.JobCard.DealerAddress, dbo.JobCard.DealerContactNumber, dbo.JobCard.WarrantyStatus, 
                      dbo.JobCard.DisplayProduct, dbo.JobCard.ProductionDate, dbo.JobCard.FactoryWarehouseDeliveryDate, dbo.JobCard.SalesDate, dbo.JobCard.WarrantyCardSalesDate, 
                      dbo.JobCard.CustomerProblem, dbo.JobCard.ServiceEngineerAssignDate, dbo.JobCard.TechnicianID, dbo.JobCardTechnician.TechnicianName, dbo.JobCard.ProblematicPCBBarcode, 
                      dbo.JobCard.TechnicianFoundProblem, dbo.JobCard.TechnicianSolution, dbo.JobCard.ReplacementBatteryBarcode, dbo.JobCard.TechnicianRemarks, dbo.JobCard.ServiceCharge, 
                      dbo.JobCard.PartsCharge, dbo.JobCard.TakenAmount, dbo.JobCard.HAPSBillNumber, dbo.JobCard.FaultyType, dbo.JobCard.JobStatus, dbo.JobCard.StatusReason, dbo.JobCard.JobCompletedDate, 
                      dbo.JobCard.DeliveryDateTime, dbo.JobCard.TransportType, dbo.JobCard.CourierIdentificationRecv, dbo.JobCard.CourierIdentificationDelv, dbo.JobCard.ReceiverID, dbo.JobCard.ReceiverName, 
                      dbo.JobCard.ProductSource, dbo.JobCard.CreatedDateTime, dbo.JobCard.UpdatedDateTime
                FROM         dbo.JobCard INNER JOIN
                                      dbo.JobCardTechnician ON dbo.JobCard.TechnicianID = dbo.JobCardTechnician.TechnicianID
                WHERE     (dbo.JobCard.JobNo = @JobNo)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNo;

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                jobCardInfoList.Add(new JobCardInputModel
                {
                    JobNo = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ReceivedDateTime = reader.IsDBNull(1) ? null : reader.GetDateTime(1),
                    BrID = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    ServiceCenterName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    ServiceLocationType = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    ComplainType = reader.IsDBNull(5) ? null : reader.GetString(5),
                    CustomerType = reader.IsDBNull(6) ? null : reader.GetString(6),

                    CustomerName = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                    Address = reader.IsDBNull(8) ? null : reader.GetString(8),
                    CustomerMobile = reader.IsDBNull(9) ? null : reader.GetString(9),
                    CustomerMobileAlt = reader.IsDBNull(10) ? null : reader.GetString(10),
                    Brand = reader.IsDBNull(11) ? null : reader.GetString(11),

                    Segment = reader.IsDBNull(12) ? null : reader.GetString(12),
                    Model = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
                    Barcode = reader.IsDBNull(14) ? null : reader.GetString(14),
                    DealerCode = reader.IsDBNull(15) ? null : reader.GetString(15),
                    DealerName = reader.IsDBNull(16) ? null : reader.GetString(16),

                    DealerAddress = reader.IsDBNull(17) ? null : reader.GetString(17),
                    DealerContactNumber = reader.IsDBNull(18) ? null : reader.GetString(18),
                    WarrantyStatus = reader.IsDBNull(19) ? null : reader.GetString(19),
                    DisplayProduct = reader.IsDBNull(20) ? null : reader.GetString(20),
                    ProductionDate = reader.IsDBNull(21) ? null : reader.GetDateTime(21),

                    FactoryWarehouseDeliveryDate = reader.IsDBNull(22) ? null : reader.GetDateTime(22),
                    SalesDate = reader.IsDBNull(23) ? null : reader.GetDateTime(23),
                    WarrantyCardSalesDate = reader.IsDBNull(24) ? null : reader.GetDateTime(24),
                    CustomerProblem = reader.IsDBNull(25) ? null : reader.GetString(25),
                    ServiceEngineerAssignDate = reader.IsDBNull(26) ? null : reader.GetDateTime(26),

                    TechnicianID = reader.IsDBNull(27) ? null : reader.GetString(27),
                    TechnicianName = reader.IsDBNull(28) ? null : reader.GetString(28),
                    ProblematicPCBBarcode = reader.IsDBNull(29) ? null : reader.GetString(29),
                    TechnicianFoundProblem = reader.IsDBNull(30) ? null : reader.GetString(30),
                    TechnicianSolution = reader.IsDBNull(31) ? null : reader.GetString(31),

                    ReplacementBatteryBarcode = reader.IsDBNull(32) ? null : reader.GetString(32),
                    TechnicianRemarks = reader.IsDBNull(33) ? null : reader.GetString(33),
                    ServiceCharge = reader.IsDBNull(34) ? 0m : reader.GetDecimal(34),
                    PartsCharge = reader.IsDBNull(35) ? 0m : reader.GetDecimal(35),
                    TakenAmount = reader.IsDBNull(36) ? 0m : reader.GetDecimal(36),

                    HAPSBillNumber = reader.IsDBNull(37) ? null : reader.GetString(37),
                    FaultyType = reader.IsDBNull(38) ? null : reader.GetString(38),
                    JobStatus = reader.IsDBNull(39) ? null : reader.GetString(39),
                    StatusReason = reader.IsDBNull(40) ? null : reader.GetString(40),
                    JobCompletedDate = reader.IsDBNull(41) ? null : reader.GetDateTime(41),

                    DeliveryDateTime = reader.IsDBNull(42) ? null : reader.GetDateTime(42),
                    TransportType = reader.IsDBNull(43) ? null : reader.GetString(43),
                    CourierIdentificationRecv = reader.IsDBNull(44) ? null : reader.GetString(44),
                    CourierIdentificationDelv = reader.IsDBNull(45) ? null : reader.GetString(45),
                    ReceiverID = reader.IsDBNull(46) ? null : reader.GetString(46),
                    ReceiverName = reader.IsDBNull(47) ? null : reader.GetString(47),
                    ProductSource = reader.IsDBNull(48) ? null : reader.GetString(48),
                    CreatedDateTime = reader.IsDBNull(49) ? DateTime.Now : reader.GetDateTime(49),
                    UpdatedDateTime = reader.IsDBNull(50) ? null : reader.GetDateTime(50)
                });
            }

            return jobCardInfoList;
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


        // GET: ?handler=CheckBarcode&barcode=XYZ123
        public async Task<IActionResult> OnGetCheckBarcodeAsync(string barcode, string brID, string productName = "IPS")
        {
            if (string.IsNullOrWhiteSpace(barcode) || string.IsNullOrWhiteSpace(brID) || string.IsNullOrWhiteSpace(productName))
            {
                return new JsonResult(new { isAvailable = false });
            }

            const string query = @"
                  SELECT     TOP (1) dbo.vwInvUniqueQtyRate.ItemCode, dbo.vwInvUniqueQtyRate.ItemName, dbo.vwInvUniqueQtyRate.ProductID, SUM(dbo.vwInvUniqueQtyRate.Qty) AS Qty, 
                                  dbo.vwInvUniqueQtyRate.Rate
            FROM         dbo.vwInvUniqueQtyRate INNER JOIN
                                  dbo.TBLSTC7000207990 ON dbo.vwInvUniqueQtyRate.ItemName = dbo.TBLSTC7000207990.ItemName
            WHERE     (dbo.TBLSTC7000207990.ProductName = @ProductName) AND (dbo.vwInvUniqueQtyRate.BrID = @BrID) AND (dbo.vwInvUniqueQtyRate.ProductID = @Barcode)
            GROUP BY dbo.vwInvUniqueQtyRate.ProductID, dbo.vwInvUniqueQtyRate.ItemCode, dbo.vwInvUniqueQtyRate.ItemName, dbo.vwInvUniqueQtyRate.Rate
            HAVING      (SUM(dbo.vwInvUniqueQtyRate.Qty) > 0)
            ORDER BY dbo.vwInvUniqueQtyRate.ProductID";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@ProductName", productName.Trim());
            cmd.Parameters.AddWithValue("@BrID", brID.Trim());
            cmd.Parameters.AddWithValue("@Barcode", barcode.Trim());

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new JsonResult(new
                {
                    isAvailable = true,
                    itemCode = reader.IsDBNull(0) ? "" : reader.GetString(0),
                    itemName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    productId = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    qty = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    rate = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4))
                });
            }

            return new JsonResult(new { isAvailable = false });
        }

        public List<StatusReasonModel> StatusReasonList { get; set; } = new();

        public class StatusReasonModel
        {
            public string StatusReasonName { get; set; } = string.Empty;
        }

        private async Task<List<StatusReasonModel>> LoadStatusReasonsAsync()
        {
            var statusReasons = new List<StatusReasonModel>();
            string query;
            query = @"SELECT     StatusReasonName
                FROM         dbo.JobCardStatusReason";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                statusReasons.Add(new StatusReasonModel
                {
                    StatusReasonName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return statusReasons;
        }





    }
}
