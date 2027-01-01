using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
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

        public string BillRef { get; set; }
        public string? JobRefNumber { get; set; }

        public List<JobCardSparePartDto> SparePartsList { get; set; } = new List<JobCardSparePartDto>();
        public decimal TotalSparesAmount { get; set; } = 0m;
        public async Task OnGetAsync(DateTime jobDate, string? jobNo)
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            if (!string.IsNullOrWhiteSpace(BillRef))
            {
                LoadSparePartsByJobNo(BillRef.Trim());
            }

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
            //JobRefNumber = await GetLastJobRefNumberAsync(jobDate);
            myComplainCategories = await LoadComplainCategoriesAsync(product);
            TechnicianList = await LoadTechniciansAsync();

            ProductSchemeList = await LoadProductSchemeAsync();// Load first product schemes for the dropdown
            sparePartsList = await LoadSparePartsAsync(ProductSchemeList.FirstOrDefault()?.Scheme ?? string.Empty);// Load second spare parts for the first product scheme

            TechnicianProblemList = await LoadTechnicianProblemListAsync();
            TechnicianSolutionList = await LoadTechnicianSolutionListAsync();
            FaultyTypeList= await LoadFaultyTypeListAsync();
            JobStatusReasonList = await LoadJobStatusReasonListAsync();

            VehicleTypeList = await LoadVehicleTypeListAsync();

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
                    Status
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
                            Status = rdr["Status"]?.ToString() ?? ""
                        };

                        SparePartsList.Add(item);
                        TotalSparesAmount += item.LineTotal;
                    }
                }
            }
        }

        // GET: /Service/JobCard?handler=SparePartsByJobNo&jobNo=JOB-001
        public async Task<IActionResult> OnGetSparePartsByJobNoAsync(string jobNo)
        {
            if (string.IsNullOrWhiteSpace(jobNo))
            {
                return new JsonResult(new
                {
                    success = true,
                    items = Array.Empty<JobCardSparePartDto>(),
                    totalSparesAmount = 0m
                });
            }

            SparePartsList.Clear();
            TotalSparesAmount = 0m;

            await Task.Run(() => LoadSparePartsByJobNo(jobNo.Trim()));

            return new JsonResult(new
            {
                success = true,
                items = SparePartsList,
                totalSparesAmount = TotalSparesAmount
            });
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

            public string Status { get; set; }
            public string Remarks { get; set; }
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

        //private async Task<string> GetLastJobRefNumberAsync(DateTime jobDate)
        //{
        //    // Format: JOB-18122026-001 (use yyyyMMdd if you want sortable YYYYMMDD)
        //    string prefix = $"JOB-{jobDate:ddMMyyyy}-";

        //    const string query = @"
        //    SELECT ISNULL(MAX(CAST(RIGHT(JobNo, 3) AS INT)), 0) + 1
        //    FROM dbo.JobCard WITH (UPDLOCK, HOLDLOCK)
        //    WHERE JobNo LIKE @Prefix
        //      AND LEN(JobNo) = @ExpectedLength;";

        //    await using var conn = (SqlConnection)CreateConnection();
        //    await conn.OpenAsync();

        //    await using SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync();

        //    await using var cmd = new SqlCommand(query, conn, tx);
        //    cmd.Parameters.Add("@Prefix", SqlDbType.NVarChar, 50).Value = $"{prefix}%";
        //    cmd.Parameters.Add("@ExpectedLength", SqlDbType.Int).Value = prefix.Length + 3;

        //    try
        //    {
        //        object? result = await cmd.ExecuteScalarAsync();
        //        int nextSequence = (result == null || result == DBNull.Value)
        //            ? 1
        //            : Convert.ToInt32(result);

        //        string jobNo = $"{prefix}{nextSequence:D3}";

        //        await tx.CommitAsync();
        //        return jobNo;
        //    }
        //    catch
        //    {
        //        await tx.RollbackAsync();
        //        throw;
        //    }
        //}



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
            public string? Barcode { get; set; }
            public string? PCBBarcode { get; set; }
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
            public string? JobStatusReason { get; set; }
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

           

            // 3. Update existing JobCard row when JobNo exists (preserves CreatedDateTime)
            const string updateJobCardSql = @"
        UPDATE dbo.JobCard
        SET [ReceivedDateTime] = @ReceivedDateTime,[BrID] = @BrID, [ServiceCenterName] = @ServiceCenterName,[ServiceLocationType] = @ServiceLocationType, [ComplainType] = @ComplainType,
            [OthersComplain] = @OthersComplain, [CustomerType] = @CustomerType, [CustomerName] = @CustomerName, [Address] = @Address,
            [CustomerMobile] = @CustomerMobile, [CustomerMobileAlt] = @CustomerMobileAlt, [Brand] = @Brand,
            [Segment] = @Segment, [Model] = @Model, [Barcode] = @Barcode, [PCBBarcode] = @PCBBarcode,[DealerCode] = @DealerCode,
            [DealerName] = @DealerName, [DealerAddress] = @DealerAddress, [DealerContactNumber] = @DealerContactNumber,
            [WarrantyStatus] = @WarrantyStatus, [DisplayProduct] = @DisplayProduct, [ProductionDate] = @ProductionDate,
            [FactoryWarehouseDeliveryDate] = @FactoryWarehouseDeliveryDate, [SalesDate] = @SalesDate,
            [WarrantyCardSalesDate] = @WarrantyCardSalesDate, [CustomerProblem] = @CustomerProblem,[SelfLife] = @SelfLife,
            [ServiceEngineerAssignDate] = @ServiceEngineerAssignDate, [TechnicianID] = @TechnicianID,
            [TechnicianName] = @TechnicianName, [ProblematicPCBBarcode] = @ProblematicPCBBarcode,
            [TechnicianFoundProblem] = @TechnicianFoundProblem, [TechnicianSolution] = @TechnicianSolution,
            [ReplacementBatteryBarcode] = @ReplacementBatteryBarcode, [TechnicianRemarks] = @TechnicianRemarks,
            [ServiceCharge] = @ServiceCharge, [PartsCharge] = @PartsCharge, [TakenAmount] = @TakenAmount,
            [AgentMobile] = @AgentMobile, [FaultyType] = @FaultyType, [JobStatus] = @JobStatus,[JobStatusReason] = @JobStatusReason,
            [JobCompletedDate] = @JobCompletedDate, [DeliveryDateTime] = @DeliveryDateTime,
            [TransportType] = @TransportType, [CourierIdentificationRecv] = @CourierIdentificationRecv,
            [CourierIdentificationDelv] = @CourierIdentificationDelv, [ReceiverID] = @ReceiverID,
            [ReceiverName] = @ReceiverName,[ProductSource] = @ProductSource, [UpdatedDateTime] = @UpdatedDateTime
        WHERE [JobNo] = @JobNo;";

            // 4. Insert new JobCard row when JobNo does not exist
            const string insertSql = @"
        INSERT INTO dbo.JobCard
            ([JobNo], [ReceivedDateTime], [BrID], [ServiceCenterName], [ServiceLocationType], [ComplainType], [OthersComplain], [CustomerType], [CustomerName],
             [Address], [CustomerMobile], [CustomerMobileAlt], [Brand], [Segment], [Model], [Barcode], [PCBBarcode], [DealerCode],
             [DealerName], [DealerAddress], [DealerContactNumber], [WarrantyStatus], [DisplayProduct],
             [ProductionDate], [FactoryWarehouseDeliveryDate], [SalesDate], [WarrantyCardSalesDate], [CustomerProblem],[SelfLife],
             [ServiceEngineerAssignDate], [TechnicianID], [TechnicianName], [ProblematicPCBBarcode], [TechnicianFoundProblem],
             [TechnicianSolution], [ReplacementBatteryBarcode], [TechnicianRemarks], [ServiceCharge], [PartsCharge],
             [TakenAmount], [AgentMobile], [FaultyType], [JobStatus], [JobStatusReason], [JobCompletedDate],
             [DeliveryDateTime], [TransportType], [CourierIdentificationRecv], [CourierIdentificationDelv], [ReceiverID],
             [ReceiverName], [ProductSource], [CreatedDateTime], [UpdatedDateTime])
        VALUES
            (@JobNo, @ReceivedDateTime, @BrID, @ServiceCenterName, @ServiceLocationType, @ComplainType, @OthersComplain, @CustomerType, @CustomerName, @Address,
             @CustomerMobile, @CustomerMobileAlt, @Brand, @Segment, @Model, @Barcode, @PCBBarcode, @DealerCode, @DealerName,
             @DealerAddress, @DealerContactNumber, @WarrantyStatus, @DisplayProduct, @ProductionDate,
             @FactoryWarehouseDeliveryDate, @SalesDate, @WarrantyCardSalesDate, @CustomerProblem, @SelfLife, @ServiceEngineerAssignDate,
             @TechnicianID, @TechnicianName, @ProblematicPCBBarcode, @TechnicianFoundProblem, @TechnicianSolution,
             @ReplacementBatteryBarcode, @TechnicianRemarks, @ServiceCharge, @PartsCharge, @TakenAmount, @AgentMobile,
             @FaultyType, @JobStatus, @JobStatusReason, @JobCompletedDate, @DeliveryDateTime, @TransportType,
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
                    var jobStatusReason = item.JobStatusReason?.Trim();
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
                    cmd.Parameters.Add("@Barcode", SqlDbType.VarChar, 100).Value = (object?)item.Barcode ?? DBNull.Value;
                    cmd.Parameters.Add("@PCBBarcode", SqlDbType.VarChar, 100).Value = (object?)item.PCBBarcode ?? DBNull.Value;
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
                    cmd.Parameters.Add("@SelfLife", SqlDbType.Int).Value = (object?)item.SelfLife ?? DBNull.Value;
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
                    cmd.Parameters.Add("@JobStatusReason", SqlDbType.VarChar, 100).Value = jobStatusReason;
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
                              CustomerName, Address, CustomerMobile, CustomerMobileAlt, Brand, Segment, Model, Barcode, PCBBarcode,
                              DealerCode, DealerName, DealerAddress, DealerContactNumber, WarrantyStatus, DisplayProduct,
                              ProductionDate, FactoryWarehouseDeliveryDate, SalesDate, WarrantyCardSalesDate, CustomerProblem, SelfLife,
                              ServiceEngineerAssignDate, TechnicianID, TechnicianName, ProblematicPCBBarcode, TechnicianFoundProblem,
                              TechnicianSolution, ReplacementBatteryBarcode, TechnicianRemarks, ServiceCharge, PartsCharge,
                              TakenAmount, AgentMobile, FaultyType, JobStatus,JobStatusReason, JobCompletedDate, DeliveryDateTime,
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

                                CustomerName = reader["CustomerName"]?.ToString() ?? string.Empty,
                                Address = reader["Address"] == DBNull.Value ? null : reader["Address"].ToString(),
                                CustomerMobile = reader["CustomerMobile"] == DBNull.Value ? null : reader["CustomerMobile"].ToString(),
                                CustomerMobileAlt = reader["CustomerMobileAlt"] == DBNull.Value ? null : reader["CustomerMobileAlt"].ToString(),
                                Brand = reader["Brand"] == DBNull.Value ? null : reader["Brand"].ToString(),

                                Segment = reader["Segment"] == DBNull.Value ? null : reader["Segment"].ToString(),
                                Model = reader["Model"]?.ToString() ?? string.Empty,
                                Barcode = reader["Barcode"] == DBNull.Value ? null : reader["Barcode"].ToString(),
                                PCBBarcode = reader["PCBBarcode"] == DBNull.Value ? null : reader["PCBBarcode"].ToString(),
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
                                SelfLife = reader["SelfLife"] == DBNull.Value ? null : Convert.ToInt32(reader["SelfLife"]),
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
                                JobStatusReason = reader["JobStatusReason"] == DBNull.Value ? null : reader["JobStatusReason"].ToString(),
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

     
        public List<SpareParts> sparePartsList { get; set; } = new();

        public class SpareParts
        {
            public string ItemCode { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;

        }


        public async Task<List<SpareParts>> LoadSparePartsAsync(string scheme)
        {
            var spareParts = new List<SpareParts>();

            const string query = @"
                                 SELECT DISTINCT TOP (100) PERCENT ItemCode, ItemName, Scheme
                                FROM         dbo.TBLSTC7000252155
                                WHERE     (Scheme = @Scheme)";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);
            
            cmd.Parameters.AddWithValue("@Scheme", scheme.Trim());
    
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

       

        public List<ProductSchemeModel> ProductSchemeList { get; set; } = new();

        public class ProductSchemeModel
        {
            public string Scheme { get; set; } = string.Empty;
            public int Bus_ID { get; set; } = 0;
            public string ProductName { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        private async Task<List<ProductSchemeModel>> LoadProductSchemeAsync()
        {
            var scheme = new List<ProductSchemeModel>();


            string query;
            query = @"
                SELECT DISTINCT TOP (100) PERCENT dbo.TBLSTC7000252155.Scheme, dbo.TBLSTCPRODUCTS.Bus_ID, dbo.TBLSTC7000207990.ProductName, dbo.TBLSTC7000252155.Status
                FROM         dbo.TBLSTC7000252155 INNER JOIN
                                      dbo.TBLSTC7000207990 ON dbo.TBLSTC7000252155.ItemCode = dbo.TBLSTC7000207990.ItemCode INNER JOIN
                                      dbo.TBLSTCPRODUCTS ON dbo.TBLSTC7000207990.ProductName = dbo.TBLSTCPRODUCTS.ProductName INNER JOIN
                                      dbo.TBLSTC7000253766 ON dbo.TBLSTCPRODUCTS.Bus_ID = dbo.TBLSTC7000253766.Bus_ID
                WHERE     (dbo.TBLSTC7000252155.MRP > 0) AND (dbo.TBLSTCPRODUCTS.Bus_ID = 4) AND (dbo.TBLSTC7000252155.Status = N'Active')
                ORDER BY dbo.TBLSTC7000207990.ProductName";


            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);



            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                scheme.Add(new ProductSchemeModel
                {
                    Scheme = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    Bus_ID = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                    ProductName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    Status = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
                });
            }

            return scheme;
        }



        public async Task<IActionResult> OnGetSparePartPricingAsync(string scheme, string itemCode)
        {
            if (string.IsNullOrWhiteSpace(scheme) || string.IsNullOrWhiteSpace(itemCode))
                return new BadRequestResult();

            const string sql = @"
        SELECT TOP 1 ItemCode, ItemName, Scheme, MRP, Discount
        FROM dbo.TBLSTC7000252155
        WHERE Scheme = @Scheme AND ItemCode = @ItemCode";

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Scheme", SqlDbType.NVarChar, 50).Value = scheme.Trim();
            cmd.Parameters.Add("@ItemCode", SqlDbType.NVarChar, 50).Value = itemCode.Trim();

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return new NotFoundResult();

            var payload = new
            {
                itemCode = reader["ItemCode"]?.ToString(),
                mrp = reader["MRP"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["MRP"]),
                discount = reader["Discount"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["Discount"])
            };

            return new JsonResult(payload); // Or: return Content(JsonSerializer.Serialize(payload), "application/json");
        }


       

        public async Task<IActionResult> OnPostSaveSparePartsAsync([FromBody] List<JobCardSparePartDto>? items)
        {
            if (items is null || items.Count == 0)
                return new JsonResult(new { success = true, inserted = 0 });

            var validItems = items
                .Where(x => !string.IsNullOrWhiteSpace(x.JobNo) && !string.IsNullOrWhiteSpace(x.PartsCode))
                .GroupBy(x => x.PartsCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            if (validItems.Count == 0)
                return new BadRequestObjectResult(new { success = false, message = "No valid spare parts rows provided." });

            var jobNo = validItems[0].JobNo.Trim();

            await using var conn = (SqlConnection)CreateConnection();
            await conn.OpenAsync();
            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            try
            {
                // Replace existing lines for re-saves / edits of the same JobNo
                const string deleteSql = "DELETE FROM dbo.JobCardSparePart WHERE JobNo = @JobNo";
                await using (var delCmd = new SqlCommand(deleteSql, conn, tx))
                {
                    delCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = jobNo;
                    await delCmd.ExecuteNonQueryAsync();
                }

                const string insertSql = @"
            INSERT INTO dbo.JobCardSparePart
                (JobNo, PartsCode, UsedSpareParts, Quantity, UnitPrice, Discount, VAT, Status)
            VALUES
                (@JobNo, @PartsCode, @UsedSpareParts, @Quantity, @UnitPrice, @Discount, @VAT, @Status)";

                foreach (var item in validItems)
                {
                    await using var insCmd = new SqlCommand(insertSql, conn, tx);
                    insCmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 30).Value = item.JobNo.Trim();
                    insCmd.Parameters.Add("@PartsCode", SqlDbType.VarChar, 50).Value = item.PartsCode.Trim();
                    insCmd.Parameters.Add("@UsedSpareParts", SqlDbType.NVarChar, 200).Value =
                        string.IsNullOrWhiteSpace(item.UsedSpareParts) ? item.PartsCode.Trim() : item.UsedSpareParts.Trim();
                    insCmd.Parameters.Add("@Quantity", SqlDbType.Decimal).Value = item.Quantity <= 0 ? 1m : item.Quantity;
                    insCmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = Math.Max(0m, item.UnitPrice);
                    insCmd.Parameters.Add("@Discount", SqlDbType.Decimal).Value = Math.Max(0m, item.Discount);
                    insCmd.Parameters.Add("@VAT", SqlDbType.Decimal).Value = Math.Max(0m, item.VAT);
                    insCmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value =
                        string.IsNullOrWhiteSpace(item.Status) ? DBNull.Value : item.Status.Trim();

                    // Explicit precision/scale to avoid SQL Server truncation warnings
                    insCmd.Parameters["@Quantity"].Precision = 18;
                    insCmd.Parameters["@Quantity"].Scale = 3;
                    insCmd.Parameters["@UnitPrice"].Precision = 18;
                    insCmd.Parameters["@UnitPrice"].Scale = 2;
                    insCmd.Parameters["@Discount"].Precision = 18;
                    insCmd.Parameters["@Discount"].Scale = 2;
                    insCmd.Parameters["@VAT"].Precision = 18;
                    insCmd.Parameters["@VAT"].Scale = 2;

                    await insCmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, inserted = validItems.Count });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }




        // First run the delete and Update query to remove existing battery details for the given JobNo. 
        public class DeleteBatteryRequest
        {
            public string? JobNo { get; set; }
            public string? ProfileType { get; set; }
            public bool ClearIpsOnlyFields { get; set; }

            public string? FaultyType { get; set; }
            public string? ReplacementBatteryBarcode { get; set; }
            public string? TechnicianFoundProblem { get; set; }
            public string? TechnicianSolution { get; set; }
            public string? TechnicianRemarks { get; set; }
        }
        public async Task<IActionResult> OnPostDeleteBatteryDetailsAsync([FromBody] DeleteBatteryRequest? request)
        {
            var cleanJobNo = request?.JobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return BadRequest(new { success = false, message = "JobNo is required to delete battery details." });
            }

            var profileType = request?.ProfileType?.Trim().ToUpperInvariant();
            bool shouldUpdateJobCard = profileType == "IPSONLY" || request?.ClearIpsOnlyFields == true;

            const string deleteSql = @"
        DELETE FROM dbo.JobCardBatteryDetail WHERE [JobNo] = @JobNo;
        DELETE FROM dbo.JobCardIPSSolarBatteryDetail WHERE [JobNo] = @JobNo;
        DELETE FROM dbo.JobCardLiIonBatteryDetail WHERE [JobNo] = @JobNo;";

            const string updateJobCardSql = @"
        UPDATE dbo.JobCard
        SET [FaultyType] = @FaultyType,
            [ReplacementBatteryBarcode] = @ReplacementBatteryBarcode,
            [TechnicianFoundProblem] = @TechnicianFoundProblem,
            [TechnicianSolution] = @TechnicianSolution,
            [TechnicianRemarks] = @TechnicianRemarks
        WHERE RTRIM(LTRIM([JobNo])) = @JobNo;";

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            try
            {
                int deletedRows;
                await using (var deleteCmd = new SqlCommand(deleteSql, conn, tx))
                {
                    deleteCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;
                    deletedRows = await deleteCmd.ExecuteNonQueryAsync();
                }

                int updatedRows = 0;
                if (shouldUpdateJobCard)
                {
                    string? faultyType = request!.ClearIpsOnlyFields ? null : request.FaultyType?.Trim();
                    string? replacementBarcode = request.ClearIpsOnlyFields ? null : request.ReplacementBatteryBarcode?.Trim();
                    string? foundProblem = request.ClearIpsOnlyFields ? null : request.TechnicianFoundProblem;
                    string? solution = request.ClearIpsOnlyFields ? null : request.TechnicianSolution;
                    string? remarks = request.ClearIpsOnlyFields ? null : request.TechnicianRemarks;

                    await using var updateCmd = new SqlCommand(updateJobCardSql, conn, tx);
                    updateCmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;
                    updateCmd.Parameters.Add("@FaultyType", SqlDbType.NVarChar, 150).Value =
                        string.IsNullOrWhiteSpace(faultyType) ? DBNull.Value : faultyType;
                    updateCmd.Parameters.Add("@ReplacementBatteryBarcode", SqlDbType.NVarChar, 100).Value =
                        string.IsNullOrWhiteSpace(replacementBarcode) ? DBNull.Value : replacementBarcode;
                    updateCmd.Parameters.Add("@TechnicianFoundProblem", SqlDbType.NVarChar, -1).Value =
                        (object?)foundProblem ?? DBNull.Value;
                    updateCmd.Parameters.Add("@TechnicianSolution", SqlDbType.NVarChar, -1).Value =
                        (object?)solution ?? DBNull.Value;
                    updateCmd.Parameters.Add("@TechnicianRemarks", SqlDbType.NVarChar, -1).Value =
                        (object?)remarks ?? DBNull.Value;

                    updatedRows = await updateCmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();

                return new JsonResult(new
                {
                    success = true,
                    deletedRows,
                    updatedRows
                });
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

                return StatusCode(500, new { success = false, message = $"Error deleting/updating battery details: {ex.Message}" });
            }
        }

        // INSERT Function-EV & ER Battery Detail


        public class JobCardBatteryDetailInputModel
        {
            public string? JobNo { get; set; }
            public string? ProfileType { get; set; }
            public string? VehicleType { get; set; }
            public string? ChargerCondition { get; set; }
            public string? VehicleCondition { get; set; }
            public string? RoadCondition { get; set; }
            public decimal? Mileage { get; set; }

            public decimal? InitCharge_SG_Cell1 { get; set; }
            public decimal? InitCharge_SG_Cell2 { get; set; }
            public decimal? InitCharge_SG_Cell3 { get; set; }
            public decimal? InitCharge_SG_Cell4 { get; set; }
            public decimal? InitCharge_SG_Cell5 { get; set; }
            public decimal? InitCharge_SG_Cell6 { get; set; }
            public decimal? InitCharge_SG_OCV { get; set; }
            public decimal? InitCharge_SG_LV { get; set; }

            public decimal? InitCharge_V_Cell1 { get; set; }
            public decimal? InitCharge_V_Cell2 { get; set; }
            public decimal? InitCharge_V_Cell3 { get; set; }
            public decimal? InitCharge_V_Cell4 { get; set; }
            public decimal? InitCharge_V_Cell5 { get; set; }
            public decimal? InitCharge_V_Cell6 { get; set; }
            public decimal? InitCharge_V_OCV { get; set; }
            public decimal? InitCharge_V_LV { get; set; }

            public decimal? Discharge_SG_Cell1 { get; set; }
            public decimal? Discharge_SG_Cell2 { get; set; }
            public decimal? Discharge_SG_Cell3 { get; set; }
            public decimal? Discharge_SG_Cell4 { get; set; }
            public decimal? Discharge_SG_Cell5 { get; set; }
            public decimal? Discharge_SG_Cell6 { get; set; }
            public decimal? Discharge_SG_OCV { get; set; }
            public decimal? Discharge_SG_LV { get; set; }

            public decimal? Discharge_V_Cell1 { get; set; }
            public decimal? Discharge_V_Cell2 { get; set; }
            public decimal? Discharge_V_Cell3 { get; set; }
            public decimal? Discharge_V_Cell4 { get; set; }
            public decimal? Discharge_V_Cell5 { get; set; }
            public decimal? Discharge_V_Cell6 { get; set; }
            public decimal? Discharge_V_OCV { get; set; }
            public decimal? Discharge_V_LV { get; set; }
        }

        public async Task<IActionResult> OnPostSaveBatteryDetailAsync([FromBody] List<JobCardBatteryDetailInputModel> model)
        {
            if (model == null || model.Count == 0)
            {
                return BadRequest(new { success = false, message = "No EV battery detail data received." });
            }

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            const string insertSql = @"
            INSERT INTO dbo.JobCardBatteryDetail
            ([JobNo], [ProfileType], [VehicleType], [ChargerCondition], [VehicleCondition], [RoadCondition], [Mileage],
             [InitCharge_SG_Cell1], [InitCharge_SG_Cell2], [InitCharge_SG_Cell3], [InitCharge_SG_Cell4],
             [InitCharge_SG_Cell5], [InitCharge_SG_Cell6], [InitCharge_SG_OCV], [InitCharge_SG_LV],
             [InitCharge_V_Cell1], [InitCharge_V_Cell2], [InitCharge_V_Cell3], [InitCharge_V_Cell4],
             [InitCharge_V_Cell5], [InitCharge_V_Cell6], [InitCharge_V_OCV], [InitCharge_V_LV],
             [Discharge_SG_Cell1], [Discharge_SG_Cell2], [Discharge_SG_Cell3], [Discharge_SG_Cell4],
             [Discharge_SG_Cell5], [Discharge_SG_Cell6], [Discharge_SG_OCV], [Discharge_SG_LV],
             [Discharge_V_Cell1], [Discharge_V_Cell2], [Discharge_V_Cell3], [Discharge_V_Cell4],
             [Discharge_V_Cell5], [Discharge_V_Cell6], [Discharge_V_OCV], [Discharge_V_LV])
            VALUES
            (@JobNo, @ProfileType, @VehicleType, @ChargerCondition, @VehicleCondition, @RoadCondition, @Mileage,
             @InitCharge_SG_Cell1, @InitCharge_SG_Cell2, @InitCharge_SG_Cell3, @InitCharge_SG_Cell4,
             @InitCharge_SG_Cell5, @InitCharge_SG_Cell6, @InitCharge_SG_OCV, @InitCharge_SG_LV,
             @InitCharge_V_Cell1, @InitCharge_V_Cell2, @InitCharge_V_Cell3, @InitCharge_V_Cell4,
             @InitCharge_V_Cell5, @InitCharge_V_Cell6, @InitCharge_V_OCV, @InitCharge_V_LV,
             @Discharge_SG_Cell1, @Discharge_SG_Cell2, @Discharge_SG_Cell3, @Discharge_SG_Cell4,
             @Discharge_SG_Cell5, @Discharge_SG_Cell6, @Discharge_SG_OCV, @Discharge_SG_LV,
             @Discharge_V_Cell1, @Discharge_V_Cell2, @Discharge_V_Cell3, @Discharge_V_Cell4,
             @Discharge_V_Cell5, @Discharge_V_Cell6, @Discharge_V_OCV, @Discharge_V_LV);";

            static void AddDecimalParam(SqlCommand cmd, string name, decimal? value, byte precision, byte scale)
            {
                var param = cmd.Parameters.Add(name, SqlDbType.Decimal);
                param.Precision = precision;
                param.Scale = scale;
                param.Value = (object?)value ?? DBNull.Value;
            }

            try
            {
                foreach (var item in model)
                {
                    var jobNoTrimmed = item.JobNo?.Trim();

                    await using var cmd = new SqlCommand(insertSql, conn, tx);

                    cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = (object?)jobNoTrimmed ?? DBNull.Value;
                    cmd.Parameters.Add("@VehicleType", SqlDbType.NVarChar, 100).Value = (object?)item.VehicleType ?? DBNull.Value;
                    cmd.Parameters.Add("@ProfileType", SqlDbType.NVarChar, 100).Value = (object?)item.ProfileType ?? DBNull.Value;
                    cmd.Parameters.Add("@ChargerCondition", SqlDbType.VarChar, 20).Value = (object?)item.ChargerCondition ?? DBNull.Value;
                    cmd.Parameters.Add("@VehicleCondition", SqlDbType.VarChar, 20).Value = (object?)item.VehicleCondition ?? DBNull.Value;
                    cmd.Parameters.Add("@RoadCondition", SqlDbType.NVarChar, 100).Value = (object?)item.RoadCondition ?? DBNull.Value;

                    AddDecimalParam(cmd, "@Mileage", item.Mileage, 18, 2);

                    // InitCharge SG (decimal 10, 3)
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell1", item.InitCharge_SG_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell2", item.InitCharge_SG_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell3", item.InitCharge_SG_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell4", item.InitCharge_SG_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell5", item.InitCharge_SG_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_Cell6", item.InitCharge_SG_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_OCV", item.InitCharge_SG_OCV, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_SG_LV", item.InitCharge_SG_LV, 10, 3);

                    // InitCharge V (decimal 10, 3)
                    AddDecimalParam(cmd, "@InitCharge_V_Cell1", item.InitCharge_V_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_Cell2", item.InitCharge_V_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_Cell3", item.InitCharge_V_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_Cell4", item.InitCharge_V_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_Cell5", item.InitCharge_V_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_Cell6", item.InitCharge_V_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_OCV", item.InitCharge_V_OCV, 10, 3);
                    AddDecimalParam(cmd, "@InitCharge_V_LV", item.InitCharge_V_LV, 10, 3);

                    // Discharge SG (decimal 10, 3)
                    AddDecimalParam(cmd, "@Discharge_SG_Cell1", item.Discharge_SG_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_Cell2", item.Discharge_SG_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_Cell3", item.Discharge_SG_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_Cell4", item.Discharge_SG_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_Cell5", item.Discharge_SG_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_Cell6", item.Discharge_SG_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_OCV", item.Discharge_SG_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_SG_LV", item.Discharge_SG_LV, 10, 3);

                    // Discharge V (decimal 10, 3)
                    AddDecimalParam(cmd, "@Discharge_V_Cell1", item.Discharge_V_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_Cell2", item.Discharge_V_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_Cell3", item.Discharge_V_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_Cell4", item.Discharge_V_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_Cell5", item.Discharge_V_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_Cell6", item.Discharge_V_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_OCV", item.Discharge_V_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Discharge_V_LV", item.Discharge_V_LV, 10, 3);

                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, message = "EV battery detail saved successfully!" });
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

        public async Task<IActionResult> OnGetBatteryDetailByJobNoAsync(string? jobNo)
        {
            var cleanJobNo = jobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return new JsonResult(new { success = true, item = (object?)null });
            }

            const string sql = @"
            SELECT TOP 1
                [JobNo], [ProfileType], [VehicleType], [ChargerCondition], [VehicleCondition], [RoadCondition], [Mileage],
                [InitCharge_SG_Cell1], [InitCharge_SG_Cell2], [InitCharge_SG_Cell3], [InitCharge_SG_Cell4],
                [InitCharge_SG_Cell5], [InitCharge_SG_Cell6], [InitCharge_SG_OCV], [InitCharge_SG_LV],
                [InitCharge_V_Cell1], [InitCharge_V_Cell2], [InitCharge_V_Cell3], [InitCharge_V_Cell4],
                [InitCharge_V_Cell5], [InitCharge_V_Cell6], [InitCharge_V_OCV], [InitCharge_V_LV],
                [Discharge_SG_Cell1], [Discharge_SG_Cell2], [Discharge_SG_Cell3], [Discharge_SG_Cell4],
                [Discharge_SG_Cell5], [Discharge_SG_Cell6], [Discharge_SG_OCV], [Discharge_SG_LV],
                [Discharge_V_Cell1], [Discharge_V_Cell2], [Discharge_V_Cell3], [Discharge_V_Cell4],
                [Discharge_V_Cell5], [Discharge_V_Cell6], [Discharge_V_OCV], [Discharge_V_LV]
            FROM dbo.JobCardBatteryDetail
            WHERE [JobNo] = @JobNo;";

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                if (conn.State != ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return new JsonResult(new { success = true, item = (object?)null });
                }

                static decimal? GetNullableDecimal(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetDecimal(idx);
                }

                static string? GetNullableString(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetString(idx).Trim();
                }

                var item = new JobCardBatteryDetailInputModel
                {
                    JobNo = GetNullableString(reader, "JobNo"),
                    ProfileType = GetNullableString(reader, "ProfileType"),
                    VehicleType = GetNullableString(reader, "VehicleType"),
                    ChargerCondition = GetNullableString(reader, "ChargerCondition"),
                    VehicleCondition = GetNullableString(reader, "VehicleCondition"),
                    RoadCondition = GetNullableString(reader, "RoadCondition"),
                    Mileage = GetNullableDecimal(reader, "Mileage"),

                    InitCharge_SG_Cell1 = GetNullableDecimal(reader, "InitCharge_SG_Cell1"),
                    InitCharge_SG_Cell2 = GetNullableDecimal(reader, "InitCharge_SG_Cell2"),
                    InitCharge_SG_Cell3 = GetNullableDecimal(reader, "InitCharge_SG_Cell3"),
                    InitCharge_SG_Cell4 = GetNullableDecimal(reader, "InitCharge_SG_Cell4"),
                    InitCharge_SG_Cell5 = GetNullableDecimal(reader, "InitCharge_SG_Cell5"),
                    InitCharge_SG_Cell6 = GetNullableDecimal(reader, "InitCharge_SG_Cell6"),
                    InitCharge_SG_OCV = GetNullableDecimal(reader, "InitCharge_SG_OCV"),
                    InitCharge_SG_LV = GetNullableDecimal(reader, "InitCharge_SG_LV"),

                    InitCharge_V_Cell1 = GetNullableDecimal(reader, "InitCharge_V_Cell1"),
                    InitCharge_V_Cell2 = GetNullableDecimal(reader, "InitCharge_V_Cell2"),
                    InitCharge_V_Cell3 = GetNullableDecimal(reader, "InitCharge_V_Cell3"),
                    InitCharge_V_Cell4 = GetNullableDecimal(reader, "InitCharge_V_Cell4"),
                    InitCharge_V_Cell5 = GetNullableDecimal(reader, "InitCharge_V_Cell5"),
                    InitCharge_V_Cell6 = GetNullableDecimal(reader, "InitCharge_V_Cell6"),
                    InitCharge_V_OCV = GetNullableDecimal(reader, "InitCharge_V_OCV"),
                    InitCharge_V_LV = GetNullableDecimal(reader, "InitCharge_V_LV"),

                    Discharge_SG_Cell1 = GetNullableDecimal(reader, "Discharge_SG_Cell1"),
                    Discharge_SG_Cell2 = GetNullableDecimal(reader, "Discharge_SG_Cell2"),
                    Discharge_SG_Cell3 = GetNullableDecimal(reader, "Discharge_SG_Cell3"),
                    Discharge_SG_Cell4 = GetNullableDecimal(reader, "Discharge_SG_Cell4"),
                    Discharge_SG_Cell5 = GetNullableDecimal(reader, "Discharge_SG_Cell5"),
                    Discharge_SG_Cell6 = GetNullableDecimal(reader, "Discharge_SG_Cell6"),
                    Discharge_SG_OCV = GetNullableDecimal(reader, "Discharge_SG_OCV"),
                    Discharge_SG_LV = GetNullableDecimal(reader, "Discharge_SG_LV"),

                    Discharge_V_Cell1 = GetNullableDecimal(reader, "Discharge_V_Cell1"),
                    Discharge_V_Cell2 = GetNullableDecimal(reader, "Discharge_V_Cell2"),
                    Discharge_V_Cell3 = GetNullableDecimal(reader, "Discharge_V_Cell3"),
                    Discharge_V_Cell4 = GetNullableDecimal(reader, "Discharge_V_Cell4"),
                    Discharge_V_Cell5 = GetNullableDecimal(reader, "Discharge_V_Cell5"),
                    Discharge_V_Cell6 = GetNullableDecimal(reader, "Discharge_V_Cell6"),
                    Discharge_V_OCV = GetNullableDecimal(reader, "Discharge_V_OCV"),
                    Discharge_V_LV = GetNullableDecimal(reader, "Discharge_V_LV")
                };

                return new JsonResult(new { success = true, item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error loading EV battery detail: {ex.Message}" });
            }
        }



        // INSERT Function-IPS & Solar Battery Detail

        public class JobCardIPSSolarBatteryDetailInputModel
        {
            public string? JobNo { get; set; }
            public string? BatteryCategory { get; set; }
            public string? UsageProduct { get; set; }

            public decimal? Recv_SG_Cell1 { get; set; }
            public decimal? Recv_SG_Cell2 { get; set; }
            public decimal? Recv_SG_Cell3 { get; set; }
            public decimal? Recv_SG_Cell4 { get; set; }
            public decimal? Recv_SG_Cell5 { get; set; }
            public decimal? Recv_SG_Cell6 { get; set; }
            public decimal? Recv_SG_OCV { get; set; }
            public decimal? Recv_SG_LV { get; set; }

            public decimal? Recv_V_Cell1 { get; set; }
            public decimal? Recv_V_Cell2 { get; set; }
            public decimal? Recv_V_Cell3 { get; set; }
            public decimal? Recv_V_Cell4 { get; set; }
            public decimal? Recv_V_Cell5 { get; set; }
            public decimal? Recv_V_Cell6 { get; set; }
            public decimal? Recv_V_OCV { get; set; }
            public decimal? Recv_V_LV { get; set; }

            public decimal? Charge_SG_Cell1 { get; set; }
            public decimal? Charge_SG_Cell2 { get; set; }
            public decimal? Charge_SG_Cell3 { get; set; }
            public decimal? Charge_SG_Cell4 { get; set; }
            public decimal? Charge_SG_Cell5 { get; set; }
            public decimal? Charge_SG_Cell6 { get; set; }
            public decimal? Charge_SG_OCV { get; set; }
            public decimal? Charge_SG_LV { get; set; }

            public decimal? Charge_V_Cell1 { get; set; }
            public decimal? Charge_V_Cell2 { get; set; }
            public decimal? Charge_V_Cell3 { get; set; }
            public decimal? Charge_V_Cell4 { get; set; }
            public decimal? Charge_V_Cell5 { get; set; }
            public decimal? Charge_V_Cell6 { get; set; }
            public decimal? Charge_V_OCV { get; set; }
            public decimal? Charge_V_LV { get; set; }

            public decimal? Backup_Watt { get; set; }
            public decimal? Backup_DischargeAmp { get; set; }
            public decimal? Backup_TimeMinutes { get; set; }
        }

        public async Task<IActionResult> OnPostSaveIpsSolarBatteryDetailAsync([FromBody] List<JobCardIPSSolarBatteryDetailInputModel> model)
        {
            if (model == null || model.Count == 0)
            {
                return BadRequest(new { success = false, message = "No IPS/Solar battery detail data received." });
            }

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            const string insertSql = @"
        INSERT INTO dbo.JobCardIPSSolarBatteryDetail
            ([JobNo], [BatteryCategory], [UsageProduct],
             [Recv_SG_Cell1], [Recv_SG_Cell2], [Recv_SG_Cell3], [Recv_SG_Cell4],
             [Recv_SG_Cell5], [Recv_SG_Cell6], [Recv_SG_OCV], [Recv_SG_LV],
             [Recv_V_Cell1], [Recv_V_Cell2], [Recv_V_Cell3], [Recv_V_Cell4],
             [Recv_V_Cell5], [Recv_V_Cell6], [Recv_V_OCV], [Recv_V_LV],
             [Charge_SG_Cell1], [Charge_SG_Cell2], [Charge_SG_Cell3], [Charge_SG_Cell4],
             [Charge_SG_Cell5], [Charge_SG_Cell6], [Charge_SG_OCV], [Charge_SG_LV],
             [Charge_V_Cell1], [Charge_V_Cell2], [Charge_V_Cell3], [Charge_V_Cell4],
             [Charge_V_Cell5], [Charge_V_Cell6], [Charge_V_OCV], [Charge_V_LV],
             [Backup_Watt], [Backup_DischargeAmp], [Backup_TimeMinutes])
        VALUES
            (@JobNo, @BatteryCategory, @UsageProduct,
             @Recv_SG_Cell1, @Recv_SG_Cell2, @Recv_SG_Cell3, @Recv_SG_Cell4,
             @Recv_SG_Cell5, @Recv_SG_Cell6, @Recv_SG_OCV, @Recv_SG_LV,
             @Recv_V_Cell1, @Recv_V_Cell2, @Recv_V_Cell3, @Recv_V_Cell4,
             @Recv_V_Cell5, @Recv_V_Cell6, @Recv_V_OCV, @Recv_V_LV,
             @Charge_SG_Cell1, @Charge_SG_Cell2, @Charge_SG_Cell3, @Charge_SG_Cell4,
             @Charge_SG_Cell5, @Charge_SG_Cell6, @Charge_SG_OCV, @Charge_SG_LV,
             @Charge_V_Cell1, @Charge_V_Cell2, @Charge_V_Cell3, @Charge_V_Cell4,
             @Charge_V_Cell5, @Charge_V_Cell6, @Charge_V_OCV, @Charge_V_LV,
             @Backup_Watt, @Backup_DischargeAmp, @Backup_TimeMinutes);";

            static void AddDecimalParam(SqlCommand cmd, string name, decimal? value, byte precision, byte scale)
            {
                var param = cmd.Parameters.Add(name, SqlDbType.Decimal);
                param.Precision = precision;
                param.Scale = scale;
                param.Value = (object?)value ?? DBNull.Value;
            }

            try
            {
                foreach (var item in model)
                {
                    var jobNoTrimmed = item.JobNo?.Trim();
                    if (string.IsNullOrWhiteSpace(jobNoTrimmed))
                    {
                        continue;
                    }

                    await using var cmd = new SqlCommand(insertSql, conn, tx);

                    cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNoTrimmed;
                    cmd.Parameters.Add("@BatteryCategory", SqlDbType.NVarChar, 50).Value = (object?)item.BatteryCategory?.Trim() ?? DBNull.Value;
                    cmd.Parameters.Add("@UsageProduct", SqlDbType.NVarChar, 150).Value = (object?)item.UsageProduct ?? DBNull.Value;

                    // Recv SG (decimal 10, 3)
                    AddDecimalParam(cmd, "@Recv_SG_Cell1", item.Recv_SG_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_Cell2", item.Recv_SG_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_Cell3", item.Recv_SG_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_Cell4", item.Recv_SG_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_Cell5", item.Recv_SG_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_Cell6", item.Recv_SG_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_OCV", item.Recv_SG_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Recv_SG_LV", item.Recv_SG_LV, 10, 3);

                    // Recv V (decimal 10, 3)
                    AddDecimalParam(cmd, "@Recv_V_Cell1", item.Recv_V_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_Cell2", item.Recv_V_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_Cell3", item.Recv_V_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_Cell4", item.Recv_V_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_Cell5", item.Recv_V_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_Cell6", item.Recv_V_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_OCV", item.Recv_V_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Recv_V_LV", item.Recv_V_LV, 10, 3);

                    // Charge SG (decimal 10, 3)
                    AddDecimalParam(cmd, "@Charge_SG_Cell1", item.Charge_SG_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_Cell2", item.Charge_SG_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_Cell3", item.Charge_SG_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_Cell4", item.Charge_SG_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_Cell5", item.Charge_SG_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_Cell6", item.Charge_SG_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_OCV", item.Charge_SG_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Charge_SG_LV", item.Charge_SG_LV, 10, 3);

                    // Charge V (decimal 10, 3)
                    AddDecimalParam(cmd, "@Charge_V_Cell1", item.Charge_V_Cell1, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_Cell2", item.Charge_V_Cell2, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_Cell3", item.Charge_V_Cell3, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_Cell4", item.Charge_V_Cell4, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_Cell5", item.Charge_V_Cell5, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_Cell6", item.Charge_V_Cell6, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_OCV", item.Charge_V_OCV, 10, 3);
                    AddDecimalParam(cmd, "@Charge_V_LV", item.Charge_V_LV, 10, 3);

                    // Backup (decimal 18, 2)
                    AddDecimalParam(cmd, "@Backup_Watt", item.Backup_Watt, 18, 2);
                    AddDecimalParam(cmd, "@Backup_DischargeAmp", item.Backup_DischargeAmp, 18, 2);
                    AddDecimalParam(cmd, "@Backup_TimeMinutes", item.Backup_TimeMinutes, 18, 2);

                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, message = "IPS/Solar battery detail saved successfully!" });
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

        public async Task<IActionResult> OnGetIpsSolarBatteryDetailByJobNoAsync(string? jobNo)
        {
            var cleanJobNo = jobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return new JsonResult(new { success = true, item = (object?)null });
            }

            const string sql = @"
        SELECT TOP 1
            [JobNo], [BatteryCategory], [UsageProduct],
            [Recv_SG_Cell1], [Recv_SG_Cell2], [Recv_SG_Cell3], [Recv_SG_Cell4],
            [Recv_SG_Cell5], [Recv_SG_Cell6], [Recv_SG_OCV], [Recv_SG_LV],
            [Recv_V_Cell1], [Recv_V_Cell2], [Recv_V_Cell3], [Recv_V_Cell4],
            [Recv_V_Cell5], [Recv_V_Cell6], [Recv_V_OCV], [Recv_V_LV],
            [Charge_SG_Cell1], [Charge_SG_Cell2], [Charge_SG_Cell3], [Charge_SG_Cell4],
            [Charge_SG_Cell5], [Charge_SG_Cell6], [Charge_SG_OCV], [Charge_SG_LV],
            [Charge_V_Cell1], [Charge_V_Cell2], [Charge_V_Cell3], [Charge_V_Cell4],
            [Charge_V_Cell5], [Charge_V_Cell6], [Charge_V_OCV], [Charge_V_LV],
            [Backup_Watt], [Backup_DischargeAmp], [Backup_TimeMinutes]
        FROM dbo.JobCardIPSSolarBatteryDetail
        WHERE [JobNo] = @JobNo;";

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                if (conn.State != ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return new JsonResult(new { success = true, item = (object?)null });
                }

                static decimal? GetNullableDecimal(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetDecimal(idx);
                }

                static string? GetNullableString(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetString(idx).Trim();
                }

                var item = new JobCardIPSSolarBatteryDetailInputModel
                {
                    JobNo = GetNullableString(reader, "JobNo"),
                    BatteryCategory = GetNullableString(reader, "BatteryCategory"),
                    UsageProduct = GetNullableString(reader, "UsageProduct"),

                    Recv_SG_Cell1 = GetNullableDecimal(reader, "Recv_SG_Cell1"),
                    Recv_SG_Cell2 = GetNullableDecimal(reader, "Recv_SG_Cell2"),
                    Recv_SG_Cell3 = GetNullableDecimal(reader, "Recv_SG_Cell3"),
                    Recv_SG_Cell4 = GetNullableDecimal(reader, "Recv_SG_Cell4"),
                    Recv_SG_Cell5 = GetNullableDecimal(reader, "Recv_SG_Cell5"),
                    Recv_SG_Cell6 = GetNullableDecimal(reader, "Recv_SG_Cell6"),
                    Recv_SG_OCV = GetNullableDecimal(reader, "Recv_SG_OCV"),
                    Recv_SG_LV = GetNullableDecimal(reader, "Recv_SG_LV"),

                    Recv_V_Cell1 = GetNullableDecimal(reader, "Recv_V_Cell1"),
                    Recv_V_Cell2 = GetNullableDecimal(reader, "Recv_V_Cell2"),
                    Recv_V_Cell3 = GetNullableDecimal(reader, "Recv_V_Cell3"),
                    Recv_V_Cell4 = GetNullableDecimal(reader, "Recv_V_Cell4"),
                    Recv_V_Cell5 = GetNullableDecimal(reader, "Recv_V_Cell5"),
                    Recv_V_Cell6 = GetNullableDecimal(reader, "Recv_V_Cell6"),
                    Recv_V_OCV = GetNullableDecimal(reader, "Recv_V_OCV"),
                    Recv_V_LV = GetNullableDecimal(reader, "Recv_V_LV"),

                    Charge_SG_Cell1 = GetNullableDecimal(reader, "Charge_SG_Cell1"),
                    Charge_SG_Cell2 = GetNullableDecimal(reader, "Charge_SG_Cell2"),
                    Charge_SG_Cell3 = GetNullableDecimal(reader, "Charge_SG_Cell3"),
                    Charge_SG_Cell4 = GetNullableDecimal(reader, "Charge_SG_Cell4"),
                    Charge_SG_Cell5 = GetNullableDecimal(reader, "Charge_SG_Cell5"),
                    Charge_SG_Cell6 = GetNullableDecimal(reader, "Charge_SG_Cell6"),
                    Charge_SG_OCV = GetNullableDecimal(reader, "Charge_SG_OCV"),
                    Charge_SG_LV = GetNullableDecimal(reader, "Charge_SG_LV"),

                    Charge_V_Cell1 = GetNullableDecimal(reader, "Charge_V_Cell1"),
                    Charge_V_Cell2 = GetNullableDecimal(reader, "Charge_V_Cell2"),
                    Charge_V_Cell3 = GetNullableDecimal(reader, "Charge_V_Cell3"),
                    Charge_V_Cell4 = GetNullableDecimal(reader, "Charge_V_Cell4"),
                    Charge_V_Cell5 = GetNullableDecimal(reader, "Charge_V_Cell5"),
                    Charge_V_Cell6 = GetNullableDecimal(reader, "Charge_V_Cell6"),
                    Charge_V_OCV = GetNullableDecimal(reader, "Charge_V_OCV"),
                    Charge_V_LV = GetNullableDecimal(reader, "Charge_V_LV"),

                    Backup_Watt = GetNullableDecimal(reader, "Backup_Watt"),
                    Backup_DischargeAmp = GetNullableDecimal(reader, "Backup_DischargeAmp"),
                    Backup_TimeMinutes = GetNullableDecimal(reader, "Backup_TimeMinutes")
                };

                return new JsonResult(new { success = true, item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error loading IPS/Solar battery detail: {ex.Message}" });
            }
        }



        // INSERT Function-Lion Battery Detail
        public class JobCardLiIonBatteryDetailInputModel
        {
            public string? JobNo { get; set; }
            public string? VehicleType { get; set; }
            public string? ChargerCondition { get; set; }
            public string? VehicleCondition { get; set; }
            public string? RoadCondition { get; set; }
            public string? BMSCondition { get; set; }
            public int? PassengerLoad { get; set; }
            public decimal? Mileage { get; set; }
        }


        public async Task<IActionResult> OnPostSaveLiIonBatteryDetailAsync([FromBody] List<JobCardLiIonBatteryDetailInputModel> model)
        {
            if (model == null || model.Count == 0)
            {
                return BadRequest(new { success = false, message = "No Li-ion battery detail data received." });
            }

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            const string insertSql = @"
        INSERT INTO dbo.JobCardLiIonBatteryDetail
            ([JobNo], [VehicleType], [ChargerCondition], [VehicleCondition],
             [RoadCondition], [BMSCondition], [PassengerLoad], [Mileage])
        VALUES
            (@JobNo, @VehicleType, @ChargerCondition, @VehicleCondition,
             @RoadCondition, @BMSCondition, @PassengerLoad, @Mileage);";

            try
            {
                foreach (var item in model)
                {
                    var jobNoTrimmed = item.JobNo?.Trim();
                    if (string.IsNullOrWhiteSpace(jobNoTrimmed))
                    {
                        continue;
                    }

                    await using var cmd = new SqlCommand(insertSql, conn, tx);

                    cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = jobNoTrimmed;
                    cmd.Parameters.Add("@VehicleType", SqlDbType.NVarChar, 100).Value = (object?)item.VehicleType ?? DBNull.Value;
                    cmd.Parameters.Add("@ChargerCondition", SqlDbType.VarChar, 20).Value = (object?)item.ChargerCondition ?? DBNull.Value;
                    cmd.Parameters.Add("@VehicleCondition", SqlDbType.VarChar, 20).Value = (object?)item.VehicleCondition ?? DBNull.Value;
                    cmd.Parameters.Add("@RoadCondition", SqlDbType.NVarChar, 100).Value = (object?)item.RoadCondition ?? DBNull.Value;
                    cmd.Parameters.Add("@BMSCondition", SqlDbType.VarChar, 20).Value = (object?)item.BMSCondition ?? DBNull.Value;

                    var passengerParam = cmd.Parameters.Add("@PassengerLoad", SqlDbType.Int);
                    passengerParam.Value = (object?)item.PassengerLoad ?? DBNull.Value;

                    var mileageParam = cmd.Parameters.Add("@Mileage", SqlDbType.Decimal);
                    mileageParam.Precision = 18;
                    mileageParam.Scale = 2;
                    mileageParam.Value = (object?)item.Mileage ?? DBNull.Value;

                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return new JsonResult(new { success = true, message = "Li-ion battery detail saved successfully!" });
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

        public async Task<IActionResult> OnGetLiIonBatteryDetailByJobNoAsync(string? jobNo)
        {
            var cleanJobNo = jobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return new JsonResult(new { success = true, item = (object?)null });
            }

            const string sql = @"
        SELECT TOP 1
            [JobNo], [VehicleType], [ChargerCondition], [VehicleCondition],
            [RoadCondition], [BMSCondition], [PassengerLoad], [Mileage]
        FROM dbo.JobCardLiIonBatteryDetail
        WHERE [JobNo] = @JobNo;";

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                if (conn.State != ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return new JsonResult(new { success = true, item = (object?)null });
                }

                static string? GetNullableString(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetString(idx).Trim();
                }

                static int? GetNullableInt(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetInt32(idx);
                }

                static decimal? GetNullableDecimal(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetDecimal(idx);
                }

                var item = new JobCardLiIonBatteryDetailInputModel
                {
                    JobNo = GetNullableString(reader, "JobNo"),
                    VehicleType = GetNullableString(reader, "VehicleType"),
                    ChargerCondition = GetNullableString(reader, "ChargerCondition"),
                    VehicleCondition = GetNullableString(reader, "VehicleCondition"),
                    RoadCondition = GetNullableString(reader, "RoadCondition"),
                    BMSCondition = GetNullableString(reader, "BMSCondition"),
                    PassengerLoad = GetNullableInt(reader, "PassengerLoad"),
                    Mileage = GetNullableDecimal(reader, "Mileage")
                };

                return new JsonResult(new { success = true, item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error loading Li-ion battery detail: {ex.Message}" });
            }
        }




        public class JobCardIpsOnlyUpdateInputModel
        {
            public string? JobNo { get; set; }
            public string? FaultyType { get; set; }
            public string? ReplacementBatteryBarcode { get; set; }
            public string? TechnicianFoundProblem { get; set; }
            public string? TechnicianSolution { get; set; }
            public string? TechnicianRemarks { get; set; }
        }



        public async Task<IActionResult> OnPostUpdateJobCardIpsOnlyAsync([FromBody] JobCardIpsOnlyUpdateInputModel? model)
        {
            var cleanJobNo = model?.JobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return BadRequest(new { success = false, message = "JobNo is required to update IPS Only details." });
            }

            const string updateSql = @"
        UPDATE dbo.JobCard
        SET [FaultyType] = @FaultyType,
            [ReplacementBatteryBarcode] = @ReplacementBatteryBarcode,
            [TechnicianFoundProblem] = @TechnicianFoundProblem,
            [TechnicianSolution] = @TechnicianSolution,
            [TechnicianRemarks] = @TechnicianRemarks
        WHERE RTRIM(LTRIM([JobNo])) = @JobNo;";

            await using var conn = (SqlConnection)CreateConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            try
            {
                await using var cmd = new SqlCommand(updateSql, conn, tx);

                cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;
                cmd.Parameters.Add("@FaultyType", SqlDbType.NVarChar, 150).Value = (object?)model!.FaultyType?.Trim() ?? DBNull.Value;
                cmd.Parameters.Add("@ReplacementBatteryBarcode", SqlDbType.NVarChar, 100).Value = (object?)model.ReplacementBatteryBarcode?.Trim() ?? DBNull.Value;
                cmd.Parameters.Add("@TechnicianFoundProblem", SqlDbType.NVarChar, -1).Value = (object?)model.TechnicianFoundProblem ?? DBNull.Value;
                cmd.Parameters.Add("@TechnicianSolution", SqlDbType.NVarChar, -1).Value = (object?)model.TechnicianSolution ?? DBNull.Value;
                cmd.Parameters.Add("@TechnicianRemarks", SqlDbType.NVarChar, -1).Value = (object?)model.TechnicianRemarks ?? DBNull.Value;

                int affectedRows = await cmd.ExecuteNonQueryAsync();
                if (affectedRows == 0)
                {
                    await tx.RollbackAsync();
                    return NotFound(new { success = false, updatedRows = 0, message = $"No JobCard record found for JobNo '{cleanJobNo}' to update." });
                }

                await tx.CommitAsync();

                return new JsonResult(new
                {
                    success = true,
                    updatedRows = affectedRows,
                    message = "IPS Only job card details updated!"
                });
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

                return StatusCode(500, new { success = false, message = $"Error updating IPS Only details: {ex.Message}" });
            }
        }
        public async Task<IActionResult> OnGetJobCardIpsOnlyByJobNoAsync(string? jobNo)
        {
            var cleanJobNo = jobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return new JsonResult(new { success = true, item = (object?)null });
            }

            const string sql = @"
        SELECT TOP 1
            [JobNo],
            [FaultyType],
            [ReplacementBatteryBarcode],
            [TechnicianFoundProblem],
            [TechnicianSolution],
            [TechnicianRemarks]
        FROM dbo.JobCard
        WHERE RTRIM(LTRIM([JobNo])) = @JobNo;";

            try
            {
                await using var conn = (SqlConnection)CreateConnection();
                if (conn.State != ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@JobNo", SqlDbType.NVarChar, 50).Value = cleanJobNo;

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return new JsonResult(new { success = true, item = (object?)null });
                }

                static string? GetNullableString(SqlDataReader r, string col)
                {
                    int idx = r.GetOrdinal(col);
                    return r.IsDBNull(idx) ? null : r.GetString(idx).Trim();
                }

                var item = new JobCardIpsOnlyUpdateInputModel
                {
                    JobNo = GetNullableString(reader, "JobNo"),
                    FaultyType = GetNullableString(reader, "FaultyType"),
                    ReplacementBatteryBarcode = GetNullableString(reader, "ReplacementBatteryBarcode"),
                    TechnicianFoundProblem = GetNullableString(reader, "TechnicianFoundProblem"),
                    TechnicianSolution = GetNullableString(reader, "TechnicianSolution"),
                    TechnicianRemarks = GetNullableString(reader, "TechnicianRemarks")
                };

                return new JsonResult(new { success = true, item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error loading IPS Only details: {ex.Message}" });
            }
        }



        public JsonResult OnGetFindInventoryBalance(string productType, string itemCode)
        {
            double myBalance = 0;
            string myUnit = "";
            string myBalanceText = "";

            var username = HttpContext.Session.GetString("Username");

            using (SqlConnection con = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
            {
                using (SqlCommand cmd = new SqlCommand("SP_INV_REP_IND_Qty", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    // Correct parameter order
                    cmd.Parameters.Add("@ProductType", SqlDbType.VarChar, 50).Value = productType ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@ItemCode", SqlDbType.VarChar, 50).Value = itemCode ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@UserName", SqlDbType.VarChar, 50).Value = username ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@ClosingDate", SqlDbType.DateTime).Value = DateTime.Now;

                    con.Open();

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        if (dt.Rows.Count > 0 && dt.Rows[0]["Qty"] != DBNull.Value)
                        {
                            myBalance = Convert.ToDouble(dt.Rows[0]["Qty"]);
                            myUnit = dt.Rows[0]["Unit"]?.ToString() ?? "";
                        }

                        myBalanceText = myBalance.ToString("#,##0.00") + " " + myUnit;
                    }
                }
            }

            return new JsonResult(new { Balance = myBalance, Unit = myUnit, BalanceText = myBalanceText });
        }


        public List<TechnicianProblem> TechnicianProblemList { get; set; } = new();

        public class TechnicianProblem
        {
            public string TechnicianProblemName { get; set; } = string.Empty;

        }


        public async Task<List<TechnicianProblem>> LoadTechnicianProblemListAsync()
        {
            var technicianProblems = new List<TechnicianProblem>();

            const string query = @"
                               SELECT     TOP (100) PERCENT TechnicianProblemName
                    FROM         dbo.JobCardTechnicianProblem
                    ORDER BY TechnicianProblemName";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicianProblems.Add(new TechnicianProblem
                {
                    TechnicianProblemName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return technicianProblems;
        }



        public List<TechnicianSolution> TechnicianSolutionList { get; set; } = new();

        public class TechnicianSolution
        {
            public string TechnicianSolutionName { get; set; } = string.Empty;

        }


        public async Task<List<TechnicianSolution>> LoadTechnicianSolutionListAsync()
        {
            var technicianSolutions = new List<TechnicianSolution>();

            const string query = @"
                               SELECT     TOP (100) PERCENT TechnicianSolutionName
                    FROM         dbo.JobCardTechnicianSolution
                    ORDER BY TechnicianSolutionName";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                technicianSolutions.Add(new TechnicianSolution
                {
                    TechnicianSolutionName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return technicianSolutions;
        }


        public List<FaultyType> FaultyTypeList { get; set; } = new();

        public class FaultyType
        {
            public string FaultyTypeName { get; set; } = string.Empty;

        }


        public async Task<List<FaultyType>> LoadFaultyTypeListAsync()
        {
            var faultyTypes = new List<FaultyType>();

            const string query = @"
                             SELECT     TOP (100) PERCENT FaultyTypeName
                    FROM         dbo.JobCardFaultyType
                    ORDER BY FaultyTypeName";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                faultyTypes.Add(new FaultyType
                {
                    FaultyTypeName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return faultyTypes;
        }


        public List<JobStatusReason> JobStatusReasonList { get; set; } = new();

        public class JobStatusReason
        {
            public string JobStatusName { get; set; } = string.Empty;

        }


        public async Task<List<JobStatusReason>> LoadJobStatusReasonListAsync()
        {
            var jobStatusReasons = new List<JobStatusReason>();

            const string query = @"
                            SELECT     TOP (100) PERCENT JobStatusName
                FROM         dbo.JobCardStatus
                ORDER BY JobStatusName";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                jobStatusReasons.Add(new JobStatusReason
                {
                    JobStatusName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)
                });
            }

            return jobStatusReasons;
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




        public List<VehicleType> VehicleTypeList { get; set; } = new();

        public class VehicleType
        {
            public string VehicleTypeName { get; set; } = string.Empty;

        }


        public async Task<List<VehicleType>> LoadVehicleTypeListAsync()
        {
            var vehicleTypes = new List<VehicleType>();

            const string query = @"
                              SELECT     TOP (100) PERCENT VehicleTypeID, VehicleTypeName
                FROM         dbo.JobCardVehicleType
                ORDER BY VehicleTypeID";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                vehicleTypes.Add(new VehicleType
                {
                    VehicleTypeName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return vehicleTypes;
        }





    }


}
