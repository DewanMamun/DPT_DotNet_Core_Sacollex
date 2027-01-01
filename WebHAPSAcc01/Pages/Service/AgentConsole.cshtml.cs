using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using static WebSacollex.Pages.Home.RepTourVoucherModel;

namespace WebSacollex.Pages.CallCenter
{
    public class AgentConsoleModel : PageModel
    {
        private readonly IConfiguration _config;

        public AgentConsoleModel(IConfiguration config)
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

            TechnicianList = await LoadTechniciansAsync();

            if (!string.IsNullOrEmpty(jobNo))
            {
                jobcardInfoList = await LoadJobCardInfoAsync(jobNo);
            }

            if (jobDate == DateTime.MinValue)
            {
                jobDate = DateTime.Now;
            }

            var product = FindProduct(jobNo ?? "Battery");

            if (string.IsNullOrWhiteSpace(product))
            {
                product = "Battery";
            }

            branchList = await LoadBranchesAsync();
            PendingJobList = await LoadPendingJobAsync();
            JobRefNumber = await GetLastJobRefNumberAsync(jobDate);
            myComplainCategories = await LoadComplainCategoriesAsync(product);
            TechnicianList = await LoadTechniciansAsync();
            UserMobileList = await LoadUserMobilesAsync();
            TransportList = await LoadTransportsAsync();
            ServiceTypeList = await LoadServiceTypesAsync();
            ReceiverList = await LoadReceiverAsync();

            await LoadProductInfoAsync();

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
            // Format: JOB-18122026-001 (use yyyyMMdd if you want sortable YYYYMMDD)
            string prefix = $"JOB-{jobDate:ddMMyyyy}-";

            const string query = @"
            SELECT ISNULL(MAX(CAST(RIGHT(JobNo, 3) AS INT)), 0) + 1
            FROM dbo.JobCard WITH (UPDLOCK, HOLDLOCK)
            WHERE JobNo LIKE @Prefix
              AND LEN(JobNo) = @ExpectedLength;";

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            await using SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync();

            await using var cmd = new SqlCommand(query, conn, tx);
            cmd.Parameters.Add("@Prefix", SqlDbType.NVarChar, 50).Value = $"{prefix}%";
            cmd.Parameters.Add("@ExpectedLength", SqlDbType.Int).Value = prefix.Length + 3;

            try
            {
                object? result = await cmd.ExecuteScalarAsync();
                int nextSequence = (result == null || result == DBNull.Value)
                    ? 1
                    : Convert.ToInt32(result);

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

        public async Task<List<ComplainCategories>> LoadComplainCategoriesAsync(string prdGroup)
        {
           
            var categories = new List<ComplainCategories>();

            const string query = @"
                                 SELECT     TOP (100) PERCENT ComplainTypeCode, ComplainTypeName, ComplainTypeGroup
                            FROM         dbo.JobCardComplainType
                            WHERE     (IsActive = 1) AND (ComplainTypeGroup = @Group)
                            ORDER BY ComplainTypeCode";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            cmd.Parameters.Add("@Group", SqlDbType.NVarChar, 100).Value = prdGroup;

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

        // GET: ?handler=ComplainCategories&product=IPS
        public async Task<IActionResult> OnGetComplainCategoriesAsync(string? product)
        {
            var group = (!string.IsNullOrWhiteSpace(product) && product.Contains("IPS", StringComparison.OrdinalIgnoreCase))
                ? "IPS"
                : "Battery";

            var rows = await LoadComplainCategoriesAsync(group);
            return new JsonResult(rows);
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
            public string? OthersComplain { get; set; }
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
            public string ModelOptional { get; set; } = string.Empty;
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
            public int? SelfLife { get; set; } = 0;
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
            public string? AgentMobile { get; set; }
            public string? FaultyType { get; set; }
            public string? JobStatus { get; set; } 
            public string? ServiceType { get; set; }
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


            // 2. Update existing JobCard row when JobNo exists (preserves CreatedDateTime)
            const string updateJobCardSql = @"
        UPDATE dbo.JobCard
        SET [ReceivedDateTime] = @ReceivedDateTime,[BrID] = @BrID, [ServiceCenterName] = @ServiceCenterName,[ServiceLocationType] = @ServiceLocationType, [ComplainType] = @ComplainType,
            [OthersComplain] = @OthersComplain, [CustomerType] = @CustomerType,  [CustomerName] = @CustomerName, [Address] = @Address,
            [CustomerMobile] = @CustomerMobile, [CustomerMobileAlt] = @CustomerMobileAlt, [Brand] = @Brand,
            [Segment] = @Segment, [Model] = @Model, [ModelOptional] = @ModelOptional,[Barcode] = @Barcode, [DealerCode] = @DealerCode,
            [DealerName] = @DealerName, [DealerAddress] = @DealerAddress, [DealerContactNumber] = @DealerContactNumber,
            [WarrantyStatus] = @WarrantyStatus, [DisplayProduct] = @DisplayProduct, [ProductionDate] = @ProductionDate,
            [FactoryWarehouseDeliveryDate] = @FactoryWarehouseDeliveryDate, [SalesDate] = @SalesDate,
            [WarrantyCardSalesDate] = @WarrantyCardSalesDate,[SelfLife] = @SelfLife, [CustomerProblem] = @CustomerProblem,
            [ServiceEngineerAssignDate] = @ServiceEngineerAssignDate, [TechnicianID] = @TechnicianID,
            [TechnicianName] = @TechnicianName, [ProblematicPCBBarcode] = @ProblematicPCBBarcode,
            [TechnicianFoundProblem] = @TechnicianFoundProblem, [TechnicianSolution] = @TechnicianSolution,
            [ReplacementBatteryBarcode] = @ReplacementBatteryBarcode, [TechnicianRemarks] = @TechnicianRemarks,
            [ServiceCharge] = @ServiceCharge, [PartsCharge] = @PartsCharge, [TakenAmount] = @TakenAmount,
            [AgentMobile] = @AgentMobile, [FaultyType] = @FaultyType, [JobStatus] = @JobStatus,
            [ServiceType] = @ServiceType,[JobCompletedDate] = @JobCompletedDate, [DeliveryDateTime] = @DeliveryDateTime,
            [TransportType] = @TransportType, [CourierIdentificationRecv] = @CourierIdentificationRecv,
            [CourierIdentificationDelv] = @CourierIdentificationDelv, [ReceiverID] = @ReceiverID,
            [ReceiverName] = @ReceiverName,[ProductSource] = @ProductSource, [UpdatedDateTime] = @UpdatedDateTime
        WHERE [JobNo] = @JobNo;";

            // 3. Insert new JobCard row when JobNo does not exist
            const string insertSql = @"
        INSERT INTO dbo.JobCard
            ([JobNo], [ReceivedDateTime], [BrID], [ServiceCenterName], [ServiceLocationType], [ComplainType], [OthersComplain],[CustomerType],  [CustomerName],
             [Address], [CustomerMobile], [CustomerMobileAlt], [Brand], [Segment], [Model],[ModelOptional], [Barcode], [DealerCode],
             [DealerName], [DealerAddress], [DealerContactNumber], [WarrantyStatus], [DisplayProduct],
             [ProductionDate], [FactoryWarehouseDeliveryDate], [SalesDate], [WarrantyCardSalesDate], [SelfLife], [CustomerProblem],
             [ServiceEngineerAssignDate], [TechnicianID], [TechnicianName], [ProblematicPCBBarcode], [TechnicianFoundProblem],
             [TechnicianSolution], [ReplacementBatteryBarcode], [TechnicianRemarks], [ServiceCharge], [PartsCharge],
             [TakenAmount], [AgentMobile], [FaultyType], [JobStatus], [ServiceType], [JobCompletedDate],
             [DeliveryDateTime], [TransportType], [CourierIdentificationRecv], [CourierIdentificationDelv], [ReceiverID],
             [ReceiverName], [ProductSource], [CreatedDateTime], [UpdatedDateTime])
        VALUES
            (@JobNo, @ReceivedDateTime, @BrID, @ServiceCenterName, @ServiceLocationType, @ComplainType, @OthersComplain, @CustomerType, @CustomerName, @Address,
             @CustomerMobile, @CustomerMobileAlt, @Brand, @Segment, @Model,@ModelOptional, @Barcode, @DealerCode, @DealerName,
             @DealerAddress, @DealerContactNumber, @WarrantyStatus, @DisplayProduct, @ProductionDate,
             @FactoryWarehouseDeliveryDate, @SalesDate, @WarrantyCardSalesDate, @SelfLife, @CustomerProblem, @ServiceEngineerAssignDate,
             @TechnicianID, @TechnicianName, @ProblematicPCBBarcode, @TechnicianFoundProblem, @TechnicianSolution,
             @ReplacementBatteryBarcode, @TechnicianRemarks, @ServiceCharge, @PartsCharge, @TakenAmount, @AgentMobile,
             @FaultyType, @JobStatus, @ServiceType, @JobCompletedDate, @DeliveryDateTime, @TransportType,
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
                    var receiverId = string.IsNullOrWhiteSpace(item.ReceiverID) ? null : item.ReceiverID;

                    var othersComplain = string.IsNullOrWhiteSpace(item.OthersComplain) ? null : item.OthersComplain;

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
                    cmd.Parameters.Add("@OthersComplain", SqlDbType.NVarChar, 1000).Value = (object?)othersComplain ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerType", SqlDbType.NVarChar, 50).Value = (object?)item.CustomerType ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = (object?)item.CustomerName ?? DBNull.Value;
                    cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = (object?)item.Address ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobile", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobile ?? DBNull.Value;
                    cmd.Parameters.Add("@CustomerMobileAlt", SqlDbType.VarChar, 30).Value = (object?)item.CustomerMobileAlt ?? DBNull.Value;
                    cmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 100).Value = (object?)item.Brand ?? DBNull.Value;
                    cmd.Parameters.Add("@Segment", SqlDbType.NVarChar, 100).Value = (object?)item.Segment ?? DBNull.Value;
                    cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 100).Value = (object?)item.Model ?? DBNull.Value;
                    cmd.Parameters.Add("@ModelOptional", SqlDbType.NVarChar, 100).Value = (object?)item.ModelOptional ?? DBNull.Value;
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
                    cmd.Parameters.Add("@SelfLife", SqlDbType.Int).Value = (object?)item.SelfLife ?? DBNull.Value;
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

                    cmd.Parameters.Add("@AgentMobile", SqlDbType.VarChar, 15).Value = (object?)item.AgentMobile ?? DBNull.Value;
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


        private static DateTime? GetNullableDateTime(object value)
         => value == DBNull.Value ? null : Convert.ToDateTime(value);

        public async Task<List<JobCardInputModel>> LoadJobCardInfoAsync(string jobNo)
        {
            var jobCardInfoList = new List<JobCardInputModel>();

            using (SqlConnection conn = (SqlConnection)CreateConnection())
            {
                await conn.OpenAsync();

                string sql = @"SELECT JobNo, ReceivedDateTime, BrID, ServiceCenterName, ServiceLocationType, ComplainType, OthersComplain, CustomerType,
                              CustomerName, Address, CustomerMobile, CustomerMobileAlt, Brand, Segment, Model, ModelOptional, Barcode,
                              DealerCode, DealerName, DealerAddress, DealerContactNumber, WarrantyStatus, DisplayProduct,
                              ProductionDate, FactoryWarehouseDeliveryDate, SalesDate, WarrantyCardSalesDate, SelfLife, CustomerProblem,
                              ServiceEngineerAssignDate, TechnicianID, TechnicianName, ProblematicPCBBarcode, TechnicianFoundProblem,
                              TechnicianSolution, ReplacementBatteryBarcode, TechnicianRemarks, ServiceCharge, PartsCharge,
                              TakenAmount, AgentMobile, FaultyType, JobStatus, ServiceType, JobCompletedDate, DeliveryDateTime,
                              TransportType, CourierIdentificationRecv, CourierIdentificationDelv, ReceiverID, ReceiverName,
                              ProductSource, CreatedDateTime, UpdatedDateTime
                       FROM dbo.JobCard
                       WHERE JobNo = @JobNo";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@JobNo", jobNo ?? string.Empty);

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            jobCardInfoList.Add(new JobCardInputModel
                            {
                                JobNo = reader["JobNo"]?.ToString() ?? string.Empty,
                                ReceivedDateTime = GetNullableDateTime(reader["ReceivedDateTime"]),
                                BrID = reader["BrID"] == DBNull.Value ? null : Convert.ToInt32(reader["BrID"]),
                                ServiceCenterName = reader["ServiceCenterName"]?.ToString() ?? string.Empty,
                                ServiceLocationType = reader["ServiceLocationType"]?.ToString() ?? string.Empty,
                                ComplainType = reader["ComplainType"] == DBNull.Value ? null : reader["ComplainType"].ToString(),
                                OthersComplain = reader["OthersComplain"] == DBNull.Value ? null : reader["OthersComplain"].ToString(),
                                CustomerType = reader["CustomerType"] == DBNull.Value ? null : reader["CustomerType"].ToString(),
                                SelfLife = reader["SelfLife"] == DBNull.Value ? null : Convert.ToInt32(reader["SelfLife"]),

                                CustomerName = reader["CustomerName"]?.ToString() ?? string.Empty,
                                Address = reader["Address"] == DBNull.Value ? null : reader["Address"].ToString(),
                                CustomerMobile = reader["CustomerMobile"] == DBNull.Value ? null : reader["CustomerMobile"].ToString(),
                                CustomerMobileAlt = reader["CustomerMobileAlt"] == DBNull.Value ? null : reader["CustomerMobileAlt"].ToString(),
                                Brand = reader["Brand"] == DBNull.Value ? null : reader["Brand"].ToString(),

                                Segment = reader["Segment"] == DBNull.Value ? null : reader["Segment"].ToString(),
                                Model = reader["Model"]?.ToString() ?? string.Empty,
                                ModelOptional = reader["ModelOptional"]?.ToString() ?? string.Empty,
                                Barcode = reader["Barcode"] == DBNull.Value ? null : reader["Barcode"].ToString(),
                               
                                DealerCode = reader["DealerCode"] == DBNull.Value ? null : reader["DealerCode"].ToString(),
                                DealerName = reader["DealerName"] == DBNull.Value ? null : reader["DealerName"].ToString(),

                                DealerAddress = reader["DealerAddress"] == DBNull.Value ? null : reader["DealerAddress"].ToString(),
                                DealerContactNumber = reader["DealerContactNumber"] == DBNull.Value ? null : reader["DealerContactNumber"].ToString(),
                                WarrantyStatus = reader["WarrantyStatus"] == DBNull.Value ? null : reader["WarrantyStatus"].ToString(),
                                DisplayProduct = reader["DisplayProduct"] == DBNull.Value ? null : reader["DisplayProduct"].ToString(),
                                ProductionDate = GetNullableDateTime(reader["ProductionDate"]),

                                FactoryWarehouseDeliveryDate = GetNullableDateTime(reader["FactoryWarehouseDeliveryDate"]),
                                SalesDate = GetNullableDateTime(reader["SalesDate"]),
                                WarrantyCardSalesDate = GetNullableDateTime(reader["WarrantyCardSalesDate"]),
                                CustomerProblem = reader["CustomerProblem"] == DBNull.Value ? null : reader["CustomerProblem"].ToString(),
                                ServiceEngineerAssignDate = GetNullableDateTime(reader["ServiceEngineerAssignDate"]),

                                TechnicianID = reader["TechnicianID"] == DBNull.Value ? null : reader["TechnicianID"].ToString(),
                                TechnicianName = reader["TechnicianName"] == DBNull.Value ? null : reader["TechnicianName"].ToString(),
                                ProblematicPCBBarcode = reader["ProblematicPCBBarcode"] == DBNull.Value ? null : reader["ProblematicPCBBarcode"].ToString(),
                                TechnicianFoundProblem = reader["TechnicianFoundProblem"] == DBNull.Value ? null : reader["TechnicianFoundProblem"].ToString(),
                                TechnicianSolution = reader["TechnicianSolution"] == DBNull.Value ? null : reader["TechnicianSolution"].ToString(),

                                ReplacementBatteryBarcode = reader["ReplacementBatteryBarcode"] == DBNull.Value ? null : reader["ReplacementBatteryBarcode"].ToString(),
                                TechnicianRemarks = reader["TechnicianRemarks"] == DBNull.Value ? null : reader["TechnicianRemarks"].ToString(),
                                ServiceCharge = reader["ServiceCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["ServiceCharge"]),
                                PartsCharge = reader["PartsCharge"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["PartsCharge"]),
                                TakenAmount = reader["TakenAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["TakenAmount"]),

                                AgentMobile = reader["AgentMobile"] == DBNull.Value ? null : reader["AgentMobile"].ToString(),
                                FaultyType = reader["FaultyType"] == DBNull.Value ? null : reader["FaultyType"].ToString(),
                                JobStatus = reader["JobStatus"] == DBNull.Value ? null : reader["JobStatus"].ToString(),
                                ServiceType = reader["ServiceType"] == DBNull.Value ? null : reader["ServiceType"].ToString(),
                                JobCompletedDate = GetNullableDateTime(reader["JobCompletedDate"]),

                                DeliveryDateTime = GetNullableDateTime(reader["DeliveryDateTime"]),
                                TransportType = reader["TransportType"] == DBNull.Value ? null : reader["TransportType"].ToString(),
                                CourierIdentificationRecv = reader["CourierIdentificationRecv"] == DBNull.Value ? null : reader["CourierIdentificationRecv"].ToString(),
                                CourierIdentificationDelv = reader["CourierIdentificationDelv"] == DBNull.Value ? null : reader["CourierIdentificationDelv"].ToString(),
                                ReceiverID = reader["ReceiverID"] == DBNull.Value ? null : reader["ReceiverID"].ToString(),
                                ReceiverName = reader["ReceiverName"] == DBNull.Value ? null : reader["ReceiverName"].ToString(),
                                ProductSource = reader["ProductSource"] == DBNull.Value ? null : reader["ProductSource"].ToString(),
                                CreatedDateTime = GetNullableDateTime(reader["CreatedDateTime"]) ?? DateTime.Now,
                                UpdatedDateTime = GetNullableDateTime(reader["UpdatedDateTime"])
                            });
                        }
                    }
                }
            }

            return jobCardInfoList;
        }

        public List<Technician>TechnicianList { get; set; } = new();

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
                         SELECT     TOP (100) PERCENT UserID AS TechnicianID, UserName AS TechnicianName
                FROM         dbo.TBLCOM110070300
                WHERE     (UserGroup = N'Service')
                ORDER BY UserName";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

          

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicians.Add(new Technician
                {
                    TechnicianID = reader.IsDBNull(0) ? string.Empty : reader.GetInt64(0).ToString(),
                    TechnicianName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return technicians;
        }


        public List<UserMobileModel> UserMobileList { get; set; } = new();

        public class UserMobileModel
        {
            public string UserMobile { get; set; } = string.Empty;
        }

        private async Task<List<UserMobileModel>> LoadUserMobilesAsync()
        {
            var userMobiles = new List<UserMobileModel>();
            var username = HttpContext.Session.GetString("Username");
            string query;
            query = @"
                   SELECT     UserName, UserMobile
                    FROM         dbo.TBLCOM110070300
                    WHERE     (UserName = @UserName)";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            cmd.Parameters.AddWithValue("@UserName", username);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                userMobiles.Add(new UserMobileModel
                {
                    UserMobile = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return userMobiles;
        }


        public List<TransportModel> TransportList { get; set; } = new();

        public class TransportModel
        {
            public string TransportName { get; set; } = string.Empty;
        }

        private async Task<List<TransportModel>> LoadTransportsAsync()
        {
            var transports = new List<TransportModel>();
            string query;
            query = @"SELECT     TransportName
                    FROM         dbo.JobCardTransport";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                transports.Add(new TransportModel
                {
                    TransportName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return transports;
        }


        public List<ServiceTypeModel> ServiceTypeList { get; set; } = new();

        public class ServiceTypeModel
        {
            public string ServiceType { get; set; } = string.Empty;
        }

        private async Task<List<ServiceTypeModel>> LoadServiceTypesAsync()
        {
            var serviceTypes = new List<ServiceTypeModel>();
            string query;
            query = @"SELECT     ServiceTypeName
                FROM         dbo.JobCardServiceType";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                serviceTypes.Add(new ServiceTypeModel
                {
                    ServiceType = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return serviceTypes;
        }


      



        public List<ReceiverModel> ReceiverList { get; set; } = new();

        public class ReceiverModel
        {
            public string ReceiverID { get; set; } = string.Empty;
            public string ReceiverName { get; set; } = string.Empty;

        }


        public async Task<List<ReceiverModel>> LoadReceiverAsync()
        {
            var receivers = new List<ReceiverModel>();

            const string query = @"
                               SELECT     TOP (100) PERCENT ReceiverID, ReceiverName
                            FROM         dbo.JobCardReceiver
                            ORDER BY ReceiverID";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                receivers.Add(new ReceiverModel
                {
                    ReceiverID = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ReceiverName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return receivers;
        }



        public List<ProductInfoItem> ProductInfoList { get; set; } = new();

     

        public async Task<IActionResult> OnPostAsync()
        {
            // Re-populate lookup data in case ModelState is invalid and the page re-renders
            await LoadProductInfoAsync();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Your existing save logic here...

            return RedirectToPage();
        }

        private async Task LoadProductInfoAsync()
        {
            ProductInfoList.Clear();

            const string sql = @"
                SELECT DISTINCT
                    LTRIM(RTRIM(Brand)) AS Brand,
                    LTRIM(RTRIM(Product)) AS Product,
                    LTRIM(RTRIM(Model)) AS Model
                FROM JobCardProductInfo
                WHERE Brand IS NOT NULL
                  AND Product IS NOT NULL
                  AND Model IS NOT NULL
                ORDER BY Brand, Product, Model";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                ProductInfoList.Add(new ProductInfoItem
                {
                    Brand = reader["Brand"]?.ToString() ?? string.Empty,
                    Product = reader["Product"]?.ToString() ?? string.Empty,
                    Model = reader["Model"]?.ToString() ?? string.Empty
                });
            }
        }

        public sealed class ProductInfoItem
        {
            public string Brand { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
        }





        public string FindProduct(string jobNo)
        {
            string myProduct = null;

            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = @"SELECT     TOP (100) PERCENT Segment
                            FROM         dbo.JobCard
                            WHERE     (JobNo = @JobNo)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@jobNo", jobNo);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myProduct = Convert.ToString(result);
                    }
                }
            }

            return myProduct;
        }






    }
}