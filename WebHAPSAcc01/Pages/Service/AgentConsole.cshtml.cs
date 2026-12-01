using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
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

        [TempData]
        public string? StatusMessage { get; set; }

        [TempData]
        public bool IsErrorStatus { get; set; }

        public string PbxHotline { get; } = "09658695899";

        [BindProperty]
        public long CallLogId { get; set; }

        [BindProperty]
        public int CustomerId { get; set; }

        [BindProperty]
        public string? CallerNumber { get; set; }

        [BindProperty]
        public string? AgentMobile { get; set; }

        [BindProperty]
        public int DurationSeconds { get; set; }

        [BindProperty]
        public int AssetId { get; set; }

        [BindProperty]
        public string IssueCategory { get; set; } = string.Empty;

        [BindProperty]
        public string Description { get; set; } = string.Empty;

        [BindProperty]
        public string Priority { get; set; } = "Normal";

        [BindProperty]
        public string ResolutionType { get; set; } = "TechnicianVisit";

        [BindProperty]
        public bool SendSms { get; set; }

        public List<MissedCallDto> MissedCalls { get; set; } = new();
        public List<DivertNumberDto> AgentMobiles { get; set; } = new();



        public async Task OnGetAsync()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            using var conn = CreateConnection();

            myComplainCategories = await LoadComplainCategoriesAsync();
            myBDAdress = await LoadBDAddressAsync();
            myProductName = await LoadProductNameAsync();
            myCallLog = await LoadCallLogAsync();

            AgentMobiles = (await conn.QueryAsync<DivertNumberDto>(@"
                SELECT DivertId, HotlineNumber, MobileNumber, AgentName, PriorityOrder, IsActive
                FROM dbo.CC_DivertNumbers
                WHERE IsActive = 1
                ORDER BY PriorityOrder ASC, DivertId ASC")).ToList();

            if (!AgentMobiles.Any())
            {
                AgentMobiles.Add(new DivertNumberDto
                {
                    DivertId = 0,
                    HotlineNumber = PbxHotline,
                    MobileNumber = "01943220346",
                    AgentName = "Default Agent",
                    PriorityOrder = 1,
                    IsActive = true
                });
            }

            MissedCalls = (await conn.QueryAsync<MissedCallDto>(@"
                SELECT TOP 100
                    l.CallLogId,
                    l.CallerNumber,
                    l.AgentMobile,
                    l.QueueStartTime,
                    l.DurationSeconds AS WaitSeconds,
                    l.CallbackStatus,
                    l.CallbackAttempts,
                    c.CustomerName,
                    c.AreaZone,
                    (SELECT TOP 1 p.ProductName + CASE WHEN p.WarrantyEndDate >= GETDATE() THEN ' (In Warranty)' ELSE ' (Expired)' END
                     FROM dbo.CC_CustomerProducts p WHERE p.CustomerId = c.CustomerId) AS ProductSummary
                FROM dbo.CC_CallLogs l
                LEFT JOIN dbo.CC_Customers c ON l.CustomerId = c.CustomerId
                WHERE l.CallStatus = 'Missed' AND ISNULL(l.CallbackStatus, 'Pending') <> 'CalledBack'
                ORDER BY l.QueueStartTime DESC")).ToList();






        }

        // %like% search on partial digits (e.g., 194257)
        public async Task<IActionResult> OnGetSearchPartialAsync(string term)
        {
            string digits = DigitsOnly(term);
            if (digits.Length < 3)
            {
                return new JsonResult(new { matches = Array.Empty<object>(), message = "Type at least 3 digits and press Enter." });
            }

            using var conn = CreateConnection();
            var matches = (await conn.QueryAsync<PartialMatchDto>(@"
                SELECT TOP 10
                    PhoneNumber,
                    MAX(CustomerName) AS CustomerName,
                    MAX(AreaZone) AS AreaZone
                FROM
                (
                    SELECT PrimaryPhone AS PhoneNumber, CustomerName, AreaZone
                    FROM dbo.CC_Customers
                    WHERE PrimaryPhone LIKE @Pattern

                    UNION

                    SELECT AlternatePhone AS PhoneNumber, CustomerName, AreaZone
                    FROM dbo.CC_Customers
                    WHERE AlternatePhone IS NOT NULL AND AlternatePhone LIKE @Pattern

                    UNION

                    SELECT CallerNumber AS PhoneNumber, CAST(NULL AS VARCHAR(150)) AS CustomerName, CAST(NULL AS VARCHAR(100)) AS AreaZone
                    FROM dbo.CC_CallLogs
                    WHERE CallerNumber LIKE @Pattern
                ) Combined
                WHERE PhoneNumber IS NOT NULL AND PhoneNumber <> ''
                GROUP BY PhoneNumber
                ORDER BY PhoneNumber",
                new { Pattern = $"%{digits}%" })).ToList();

            return new JsonResult(new { matches });
        }

        // Full lookup with 11-digit validation
        public async Task<IActionResult> OnGetLookupCallerAsync(string query)
        {
            string clean = (query ?? string.Empty).Trim();
            string normalizedPhone = NormalizeBdMobile(clean);

            bool looksLikePhone = !Regex.IsMatch(clean, @"^[A-Za-z]");
            if (looksLikePhone && !IsValidBd11Digit(normalizedPhone))
            {
                return new JsonResult(new
                {
                    found = false,
                    invalidFormat = true,
                    message = "Invalid number format. Please enter an 11-digit mobile number (e.g. 01919194257)."
                });
            }

            using var conn = CreateConnection();

            var customer = await conn.QueryFirstOrDefaultAsync<CustomerDto>(@"
                SELECT TOP 1 c.CustomerId, c.CustomerName, c.PrimaryPhone, c.AlternatePhone, c.Address, c.AreaZone
                FROM dbo.CC_Customers c
                LEFT JOIN dbo.CC_CustomerProducts p ON c.CustomerId = p.CustomerId
                WHERE c.PrimaryPhone = @Phone OR c.AlternatePhone = @Phone OR p.SerialNumber = @Exact",
                new { Phone = normalizedPhone, Exact = clean });

            if (customer == null)
            {
                return new JsonResult(new
                {
                    found = false,
                    invalidFormat = false,
                    searchedPhone = normalizedPhone
                });
            }

            var assets = (await conn.QueryAsync<AssetDto>(@"
                SELECT AssetId, ProductName, SerialNumber, PurchaseDate, WarrantyEndDate,
                       CASE WHEN WarrantyEndDate >= GETDATE() THEN 1 ELSE 0 END AS IsInWarranty
                FROM dbo.CC_CustomerProducts
                WHERE CustomerId = @CustomerId
                ORDER BY PurchaseDate DESC",
                new { customer.CustomerId })).ToList();

            var history = (await conn.QueryAsync<ComplaintHistoryDto>(@"
                SELECT TOP 10
                    cmp.TicketNo,
                    cmp.CreatedAt,
                    cmp.IssueCategory,
                    cmp.Status,
                    l.RecordingFilePath
                FROM dbo.CC_Complaints cmp
                LEFT JOIN dbo.CC_CallLogs l ON cmp.CallLogId = l.CallLogId
                WHERE cmp.CustomerId = @CustomerId
                ORDER BY cmp.CreatedAt DESC",
                new { customer.CustomerId })).ToList();

            return new JsonResult(new { found = true, invalidFormat = false, customer, assets, history });
        }

        public async Task<IActionResult> OnPostStartCallAsync([FromBody] StartCallRequest req)
        {
            string phone = NormalizeBdMobile(req.CallerNumber);
            if (!IsValidBd11Digit(phone))
            {
                return new JsonResult(new { success = false, message = "Enter a valid 11-digit mobile number." });
            }

            if (string.IsNullOrWhiteSpace(req.AgentMobile))
            {
                return new JsonResult(new { success = false, message = "Please select an Agent Mobile number first." });
            }

            using var conn = CreateConnection();
            var customerId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 CustomerId FROM dbo.CC_Customers WHERE PrimaryPhone = @Phone OR AlternatePhone = @Phone",
                new { Phone = phone });

            long callLogId = await conn.QuerySingleAsync<long>(@"
                INSERT INTO dbo.CC_CallLogs
                    (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, AgentMobile,
                     CallStatus, QueueStartTime, AnswerTime)
                VALUES
                    (@Ref, @Phone, @CustId, @Desk, @AgentMobile,
                     'InProgress', GETDATE(), GETDATE());
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                new
                {
                    Ref = $"CALL-{DateTime.Now:yyyyMMddHHmmssfff}",
                    Phone = phone,
                    CustId = customerId,
                    Desk = PbxHotline,
                    AgentMobile = req.AgentMobile.Trim()
                });

            return new JsonResult(new { success = true, callLogId, phone });
        }

        public async Task<IActionResult> OnPostEndCallAsync([FromBody] EndCallRequest req)
        {
            using var conn = CreateConnection();
            int safeDuration = req.DurationSeconds < 0 ? 0 : req.DurationSeconds;
            string phone = NormalizeBdMobile(req.CallerNumber);

            if (req.CallLogId > 0)
            {
                await conn.ExecuteAsync(@"
                    UPDATE dbo.CC_CallLogs
                    SET CallStatus = 'Completed',
                        EndTime = GETDATE(),
                        DurationSeconds = @Dur,
                        AgentMobile = ISNULL(@AgentMobile, AgentMobile)
                    WHERE CallLogId = @CallLogId",
                    new { req.CallLogId, Dur = safeDuration, req.AgentMobile });
            }
            else if (IsValidBd11Digit(phone))
            {
                await conn.ExecuteAsync(@"
                    INSERT INTO dbo.CC_CallLogs
                        (ExternalCallRef, CallerNumber, DeskExtension, AgentMobile,
                         CallStatus, QueueStartTime, AnswerTime, EndTime, DurationSeconds)
                    VALUES
                        (@Ref, @Phone, @Desk, @AgentMobile,
                         'Completed', DATEADD(SECOND, -@Dur, GETDATE()),
                         DATEADD(SECOND, -@Dur, GETDATE()), GETDATE(), @Dur)",
                    new
                    {
                        Ref = $"END-{DateTime.Now:yyyyMMddHHmmssfff}",
                        Phone = phone,
                        Desk = PbxHotline,
                        AgentMobile = req.AgentMobile,
                        Dur = safeDuration
                    });
            }

            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostLinkPhoneToSerialAsync([FromBody] LinkSerialRequest req)
        {
            string phone = NormalizeBdMobile(req.PhoneNumber);
            if (!IsValidBd11Digit(phone))
            {
                return new JsonResult(new { success = false, message = "Phone number must be 11 digits." });
            }

            using var conn = CreateConnection();
            var customerId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 CustomerId FROM dbo.CC_CustomerProducts WHERE SerialNumber = @Serial",
                new { Serial = req.SerialNumber?.Trim() });

            if (customerId == null)
            {
                return new JsonResult(new { success = false, message = "Serial number not found in records." });
            }

            await conn.ExecuteAsync(@"
                UPDATE dbo.CC_Customers
                SET AlternatePhone = @Phone
                WHERE CustomerId = @CustId AND ISNULL(AlternatePhone, '') = ''",
                new { Phone = phone, CustId = customerId });

            return new JsonResult(new { success = true, customerId, phone });
        }

        public async Task<IActionResult> OnPostQuickRegisterAsync([FromBody] QuickRegisterRequest req)
        {
            string phone = NormalizeBdMobile(req.PrimaryPhone);
            if (!IsValidBd11Digit(phone))
            {
                return new JsonResult(new { success = false, message = "Caller phone must be an 11-digit number." });
            }

            if (string.IsNullOrWhiteSpace(req.CustomerName))
            {
                return new JsonResult(new { success = false, message = "Customer Name is required." });
            }

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int newCustomerId = await conn.QuerySingleAsync<int>(@"
                    INSERT INTO dbo.CC_Customers (CustomerName, PrimaryPhone, Address, AreaZone, CreatedAt)
                    VALUES (@Name, @Phone, @Address, @Zone, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new
                    {
                        Name = req.CustomerName.Trim(),
                        Phone = phone,
                        Address = req.Address?.Trim(),
                        Zone = req.AreaZone?.Trim()
                    }, tx);

                if (!string.IsNullOrWhiteSpace(req.ProductModel))
                {
                    await conn.ExecuteAsync(@"
                        INSERT INTO dbo.CC_CustomerProducts (CustomerId, ProductName, SerialNumber, PurchaseDate, WarrantyEndDate)
                        VALUES (@CustId, @Model, @Serial, GETDATE(), DATEADD(YEAR, 1, GETDATE()));",
                        new
                        {
                            CustId = newCustomerId,
                            Model = req.ProductModel.Trim(),
                            Serial = string.IsNullOrWhiteSpace(req.SerialNumber) ? "UNSPECIFIED" : req.SerialNumber.Trim()
                        }, tx);
                }

                if (req.CallLogId > 0)
                {
                    await conn.ExecuteAsync(
                        "UPDATE dbo.CC_CallLogs SET CustomerId = @CustId WHERE CallLogId = @CallLogId",
                        new { CustId = newCustomerId, req.CallLogId }, tx);
                }

                tx.Commit();
                return new JsonResult(new { success = true, customerId = newCustomerId, phone });
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new JsonResult(new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> OnPostSaveComplaintXXXAsync()
        {
            if (string.IsNullOrWhiteSpace(AgentMobile))
            {
                return SetError("Please select your Agent Mobile number before saving a complaint ticket.");
            }

            if (string.IsNullOrWhiteSpace(IssueCategory))
            {
                return SetError("Please select a complaint category.");
            }

            if (string.IsNullOrWhiteSpace(Description))
            {
                return SetError("Please enter the customer complaint description.");
            }

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                string cleanAgentMobile = NormalizeBdMobile(AgentMobile);
                string cleanCaller = NormalizeBdMobile(CallerNumber);

                int? validCustomerId = CustomerId > 0 ? CustomerId : null;

                // If CustomerId wasn't set, try finding an existing customer by phone number
                if (validCustomerId == null && !string.IsNullOrWhiteSpace(cleanCaller))
                {
                    validCustomerId = await conn.QueryFirstOrDefaultAsync<int?>(@"
                SELECT TOP 1 CustomerId
                FROM dbo.CC_Customers
                WHERE PrimaryPhone = @Phone OR AlternatePhone = @Phone",
                        new { Phone = cleanCaller }, tx);
                }

                // If caller number is still empty and we have a customer, fetch PrimaryPhone
                if (string.IsNullOrWhiteSpace(cleanCaller) && validCustomerId.HasValue)
                {
                    cleanCaller = await conn.QueryFirstOrDefaultAsync<string>(@"
                SELECT TOP 1 PrimaryPhone
                FROM dbo.CC_Customers
                WHERE CustomerId = @CustomerId",
                        new { CustomerId = validCustomerId.Value }, tx) ?? string.Empty;
                }

                int safeDuration = DurationSeconds < 0 ? 0 : DurationSeconds;
                long activeCallLogId = CallLogId;

                // 1. Update existing call log or insert a completed call log entry
                if (activeCallLogId > 0)
                {
                    await conn.ExecuteAsync(@"
                UPDATE dbo.CC_CallLogs
                SET CustomerId = COALESCE(@CustomerId, CustomerId),
                    AgentMobile = @AgentMobile,
                    CallStatus = 'Completed',
                    EndTime = GETDATE(),
                    DurationSeconds = CASE WHEN @DurationSeconds > 0 THEN @DurationSeconds ELSE DurationSeconds END
                WHERE CallLogId = @CallLogId",
                        new
                        {
                            CustomerId = validCustomerId,
                            AgentMobile = cleanAgentMobile,
                            DurationSeconds = safeDuration,
                            CallLogId = activeCallLogId
                        }, tx);
                }
                else
                {
                    activeCallLogId = await conn.QuerySingleAsync<long>(@"
                INSERT INTO dbo.CC_CallLogs
                    (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, AgentMobile,
                     CallStatus, QueueStartTime, AnswerTime, EndTime, DurationSeconds)
                VALUES
                    (@ExternalCallRef, @CallerNumber, @CustomerId, @DeskExtension, @AgentMobile,
                     'Completed', DATEADD(SECOND, -@DurationSeconds, GETDATE()),
                     DATEADD(SECOND, -@DurationSeconds, GETDATE()), GETDATE(), @DurationSeconds);
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                        new
                        {
                            ExternalCallRef = $"TKT-{DateTime.Now:yyyyMMddHHmmssfff}",
                            CallerNumber = cleanCaller,
                            CustomerId = validCustomerId,
                            DeskExtension = PbxHotline,
                            AgentMobile = cleanAgentMobile,
                            DurationSeconds = safeDuration
                        }, tx);
                }

                // 2. Generate next sequential ticket number: CMP-YYYY-00001
                int currentYear = DateTime.Now.Year;
                string prefix = $"CMP-{currentYear}-";

                int nextSequence = await conn.QuerySingleAsync<int>(@"
            SELECT ISNULL(MAX(CAST(RIGHT(TicketNo, 5) AS INT)), 0) + 1
            FROM dbo.CC_Complaints WITH (UPDLOCK, HOLDLOCK)
            WHERE TicketNo LIKE @Prefix",
                    new { Prefix = $"{prefix}%" }, tx);

                string ticketNo = $"{prefix}{nextSequence:D5}";
                string ticketStatus = string.Equals(ResolutionType, "PhoneSupport", StringComparison.OrdinalIgnoreCase)
                    ? "Closed"
                    : "Open";

                string createdBy = User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity.Name)
                    ? User.Identity.Name
                    : cleanAgentMobile;

                // 3. Insert complaint record into dbo.CC_Complaints
                await conn.ExecuteAsync(@"
            INSERT INTO dbo.CC_Complaints
                (TicketNo, CallLogId, CustomerId, AssetId, IssueCategory, Description,
                 Priority, ResolutionType, Status, CreatedBy, CreatedAt)
            VALUES
                (@TicketNo, @CallLogId, @CustomerId, @AssetId, @IssueCategory, @Description,
                 @Priority, @ResolutionType, @Status, @CreatedBy, GETDATE());",
                    new
                    {
                        TicketNo = ticketNo,
                        CallLogId = activeCallLogId,
                        CustomerId = validCustomerId,
                        AssetId = AssetId > 0 ? (int?)AssetId : null,
                        IssueCategory = IssueCategory.Trim(),
                        Description = Description.Trim(),
                        Priority = string.IsNullOrWhiteSpace(Priority) ? "Normal" : Priority.Trim(),
                        ResolutionType = string.IsNullOrWhiteSpace(ResolutionType) ? "TechnicianVisit" : ResolutionType.Trim(),
                        Status = ticketStatus,
                        CreatedBy = createdBy
                    }, tx);

                // 4. Mark any pending missed calls for this customer as called back
                if (validCustomerId.HasValue)
                {
                    await conn.ExecuteAsync(@"
                UPDATE dbo.CC_CallLogs
                SET CallbackStatus = 'CalledBack',
                    CustomerId = @CustomerId
                WHERE CustomerId = @CustomerId
                  AND CallStatus = 'Missed'
                  AND CallbackStatus = 'Pending'",
                        new { CustomerId = validCustomerId.Value }, tx);
                }

                tx.Commit();

                if (SendSms && !string.IsNullOrWhiteSpace(cleanCaller))
                {
                    await SendTicketConfirmationSmsAsync(cleanCaller, ticketNo);
                }

                IsErrorStatus = false;
                StatusMessage = $"Complaint ticket {ticketNo} saved successfully (Call Log #{activeCallLogId}).";
                return RedirectToPage(new { menuName = Request.Query["menuName"].ToString() });
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return SetError($"Failed to save complaint ticket: {ex.Message}");
            }


        }


        public class ComplaintDto
        {
            public int ComplaintId { get; set; }
            public string TicketNo { get; set; } = string.Empty;

            public long? CallLogId { get; set; }

            public int CustomerId { get; set; }

            public int? AssetId { get; set; }

            public string IssueCategory { get; set; } = string.Empty;

            public string Description { get; set; } = string.Empty;

            public string Priority { get; set; } = "Normal";

            public string ResolutionType { get; set; } = "TechnicianVisit";

            public string Status { get; set; } = "Open";

            public string? CreatedBy { get; set; }

            public DateTime CreatedAt { get; set; }
        }



        public async Task<IActionResult> OnPostSaveComplaintAsync([FromBody] List<ComplaintDto> model)
        {

            var username = HttpContext.Session.GetString("Username");

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                string cleanAgentMobile = NormalizeBdMobile(AgentMobile);
                string cleanCaller = NormalizeBdMobile(CallerNumber);

                int safeDuration = DurationSeconds < 0 ? 0 : DurationSeconds;
                long? activeCallLogId = model.First().CallLogId;

                int? validCustomerId = model.First().CustomerId;

                int? validAssetsId = model.First().AssetId;

                string IssueCategory = model.First().IssueCategory;
                string Description = model.First().Description;


                // 1. Generate next sequential job number: JOB-2026/11-002
                DateTime now = DateTime.Now;
                string prefix = $"JOB-{now:yyyy/MM}-";

                int nextSequence = await conn.QuerySingleAsync<int>(@"
                                    SELECT ISNULL(MAX(CAST(RIGHT(JobNo, 3) AS INT)), 0) + 1
                                    FROM dbo.vwJobCardRef WITH (UPDLOCK, HOLDLOCK)
                                    WHERE JobNo LIKE @Prefix
                                      AND LEN(JobNo) = @ExpectedLength;",
                    new
                    {
                        Prefix = $"{prefix}%",
                        ExpectedLength = prefix.Length + 3
                    }, tx);

                string jobNo = $"{prefix}{nextSequence:D3}";


                string ticketStatus = string.Equals(ResolutionType, "PhoneSupport", StringComparison.OrdinalIgnoreCase) ? "Closed" : "Open";



                // 2. Insert complaint record into dbo.CC_Complaints
                await conn.ExecuteAsync(@"
                    INSERT INTO dbo.CC_Complaints
                        (TicketNo, CallLogId, CustomerId, AssetId, IssueCategory, Description,
                         Priority, ResolutionType, Status, CreatedBy, CreatedAt)
                    VALUES
                        (@TicketNo, @CallLogId, @CustomerId, @AssetId, @IssueCategory, @Description,
                         @Priority, @ResolutionType, @Status, @CreatedBy, GETDATE());",
                    new
                    {
                        TicketNo = jobNo,
                        CallLogId = activeCallLogId,
                        CustomerId = validCustomerId,
                        AssetId = validAssetsId,
                        IssueCategory = IssueCategory?.Trim(),
                        Description = Description.Trim(),
                        Priority = string.IsNullOrWhiteSpace(Priority) ? "Normal" : Priority.Trim(),
                        ResolutionType = string.IsNullOrWhiteSpace(ResolutionType) ? "TechnicianVisit" : ResolutionType.Trim(),
                        Status = ticketStatus,
                        CreatedBy = username
                    }, tx);

                // 3. Mark any pending missed calls for this customer as called back
                if (validCustomerId.HasValue)
                {
                    await conn.ExecuteAsync(@"
                UPDATE dbo.CC_CallLogs
                SET CallbackStatus = 'CalledBack',
                    CustomerId = @CustomerId
                WHERE CustomerId = @CustomerId
                  AND CallStatus = 'Missed'
                  AND CallbackStatus = 'Pending'",
                        new { CustomerId = validCustomerId.Value }, tx);
                }

                tx.Commit();

                if (SendSms && !string.IsNullOrWhiteSpace(cleanCaller))
                {
                    await SendTicketConfirmationSmsAsync(cleanCaller, jobNo);
                }

                return new JsonResult(new { success = true, message = "Saved/Updated successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }


        }





        public async Task<IActionResult> OnPostImportMissedFromCdrAsync(IFormFile? cdrFile)
        {
            if (cdrFile == null || cdrFile.Length == 0)
            {
                return SetError("Please select a PBX CDR CSV file.");
            }

            using var conn = CreateConnection();
            int added = 0;

            using var reader = new StreamReader(cdrFile.OpenReadStream());
            string? header = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(header))
            {
                return SetError("CDR CSV file is empty.");
            }

            while (!reader.EndOfStream)
            {
                string? line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = ParseCsvLine(line);
                if (cols.Count < 4) continue;

                bool hasSerial = cols.Count >= 5 && int.TryParse(cols[0].Trim(), out _);
                string rawFrom = hasSerial ? cols[1] : cols[0];
                string rawTo = hasSerial ? cols[2] : cols[1];
                string rawDate = hasSerial ? cols[3] : cols[2];
                string rawDur = hasSerial ? cols[4] : cols[3];

                string callerPhone = NormalizeBdMobile(rawFrom);
                if (!IsValidBd11Digit(callerPhone)) continue;

                if (!DateTime.TryParse(rawDate.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime callTime) &&
                    !DateTime.TryParse(rawDate.Trim(), out callTime))
                {
                    continue;
                }

                int durationSec = ParseDurationSeconds(rawDur);
                bool isMissed = durationSec <= 0;
                string refCode = $"CDR-{callerPhone}-{callTime:yyyyMMddHHmmss}-{durationSec}";

                bool exists = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM dbo.CC_CallLogs WHERE ExternalCallRef = @Ref",
                    new { Ref = refCode }) > 0;

                if (exists) continue;

                var customerId = await conn.QueryFirstOrDefaultAsync<int?>(
                    "SELECT TOP 1 CustomerId FROM dbo.CC_Customers WHERE PrimaryPhone = @Phone OR AlternatePhone = @Phone",
                    new { Phone = callerPhone });

                await conn.ExecuteAsync(@"
                    INSERT INTO dbo.CC_CallLogs
                        (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, CallStatus,
                         QueueStartTime, AnswerTime, EndTime, DurationSeconds, CallbackStatus)
                    VALUES
                        (@Ref, @Phone, @CustId, @ToDest, @Status,
                         @CallTime, @CallTime, @CallTime, @Dur, @CallbackStatus)",
                    new
                    {
                        Ref = refCode,
                        Phone = callerPhone,
                        CustId = customerId,
                        ToDest = rawTo.Trim(),
                        Status = isMissed ? "Missed" : "Completed",
                        CallTime = callTime,
                        Dur = durationSec,
                        CallbackStatus = isMissed ? "Pending" : null
                    });

                if (isMissed) added++;
            }

            IsErrorStatus = false;
            StatusMessage = $"Loaded {added} missed call(s) from PBX CDR into Callback List.";
            return RedirectToPage(new { menuName = Request.Query["menuName"].ToString() });
        }

        public async Task<IActionResult> OnPostLogCallbackAttemptAsync([FromBody] CallbackAttemptRequest req)
        {
            using var conn = CreateConnection();
            await conn.ExecuteAsync(@"
                UPDATE dbo.CC_CallLogs
                SET CallbackAttempts = CallbackAttempts + 1,
                    CallbackStatus = @Status,
                    LastCallbackAt = GETDATE()
                WHERE CallLogId = @CallLogId",
                new { req.CallLogId, Status = req.Answered ? "CalledBack" : "Unreachable" });

            return new JsonResult(new { success = true });
        }

        private IActionResult SetError(string message)
        {
            IsErrorStatus = true;
            StatusMessage = message;
            return RedirectToPage(new { menuName = Request.Query["menuName"].ToString() });
        }

        private static string DigitsOnly(string? value) =>
            new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        private static string NormalizeBdMobile(string? phone)
        {
            string digits = DigitsOnly(phone);
            if (digits.StartsWith("880") && digits.Length == 13)
            {
                return "0" + digits.Substring(3);
            }
            return digits;
        }

        private static bool IsValidBd11Digit(string phone) =>
            phone.Length == 11 && phone.StartsWith("01") && phone.All(char.IsDigit);

        private static int ParseDurationSeconds(string? raw)
        {
            string digits = DigitsOnly(raw);
            return int.TryParse(digits, out int sec) ? sec : 0;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var sb = new StringBuilder();
            foreach (char ch in line)
            {
                if (ch == '"') inQuotes = !inQuotes;
                else if (ch == ',' && !inQuotes) { result.Add(sb.ToString().Trim()); sb.Clear(); }
                else sb.Append(ch);
            }
            result.Add(sb.ToString().Trim());
            return result;
        }

        private Task SendTicketConfirmationSmsAsync(string customerPhone, string ticketNo)
        {
            return Task.CompletedTask;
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

        public List<BDAddress> myBDAdress { get; set; } = new();

        public class BDAddress
        {
            public string Upozila { get; set; } = string.Empty;
            public string District { get; set; } = string.Empty;
        }

        public async Task<List<BDAddress>> LoadBDAddressAsync()
        {
            var addresses = new List<BDAddress>();

            const string query = @"
                                SELECT     TOP (100) PERCENT Upozila, District
                                FROM         dbo.TBL_BD_Address
                                ORDER BY Upozila";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                addresses.Add(new BDAddress
                {
                    Upozila = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    District = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return addresses;
        }



        public List<Product> myProductName { get; set; } = new();

        public class Product
        {
            public string ProductName { get; set; } = string.Empty;

        }

        public async Task<List<Product>> LoadProductNameAsync()
        {
            var product = new List<Product>();

            const string query = @"SELECT     TOP (100) PERCENT ProductName, InvType
                                FROM         dbo.TBLSTCPRODUCTS
                                WHERE     (InvType = N'Unique')
                                ORDER BY ProductName";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                product.Add(new Product
                {
                    ProductName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0)

                });
            }

            return product;
        }



        public List<ItemCodeName> myItemCodeName { get; set; } = new();

        public class ItemCodeName
        {
            public string ItemCode { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
        }

        public async Task<List<ItemCodeName>> LoadItemCodeNameAsync(string productName)
        {
            var itemCodeNames = new List<ItemCodeName>();

            const string query = @"
                                SELECT TOP (100) PERCENT ItemCode, ItemName
                                FROM dbo.TBLSTC7000207990
                                WHERE GStatus = N'AH' AND ProductName = @ProductName
                                ORDER BY ItemCode";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            // Add parameter BEFORE opening/executing the command
            cmd.Parameters.Add("@ProductName", SqlDbType.NVarChar, 200).Value = productName ?? string.Empty;

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                itemCodeNames.Add(new ItemCodeName
                {
                    ItemCode = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    ItemName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
                });
            }

            return itemCodeNames;
        }


        public async Task<JsonResult> OnGetItemsByProductAsync(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName))
            {
                return new JsonResult(Array.Empty<object>());
            }

            var items = await LoadItemCodeNameAsync(productName);

            var result = items.Select(x => new
            {
                label = $"{x.ItemCode} - {x.ItemName}",
                value = $"{x.ItemCode} - {x.ItemName}",
                itemCode = x.ItemCode,
                itemName = x.ItemName
            });

            return new JsonResult(result);
        }


        public List<CallQueueLogItem> myCallLog { get; set; } = new();

        public class CallQueueLogItem
        {
            public long CallLogId { get; set; }
            public string CallerNumber { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string AreaZone { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public DateTime? QueueStartTime { get; set; }
            public DateTime? EndTime { get; set; }
            public string AgentMobile { get; set; } = string.Empty;
        }

        public async Task<List<CallQueueLogItem>> LoadCallLogAsync()
        {
            var callLogs = new List<CallQueueLogItem>();

            const string query = @"
                            SELECT     dbo.CC_CallLogs.CallLogId, dbo.CC_CallLogs.CallerNumber, dbo.CC_Customers.CustomerName, dbo.CC_Customers.AreaZone, dbo.CC_Customers.Address, dbo.CC_CallLogs.QueueStartTime, 
                        dbo.CC_CallLogs.EndTime, dbo.CC_CallLogs.AgentMobile
                        FROM         dbo.CC_CallLogs INNER JOIN
                        dbo.CC_Customers ON dbo.CC_CallLogs.CallerNumber = dbo.CC_Customers.PrimaryPhone";

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                callLogs.Add(new CallQueueLogItem
                {
                    CallLogId = reader.IsDBNull(0) ? 0L : reader.GetInt64(0),
                    CallerNumber = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    CustomerName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    AreaZone = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    Address = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    QueueStartTime = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                    EndTime = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                    AgentMobile = reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
                });
            }

            return callLogs;
        }









        public class DivertNumberDto
        {
            public int DivertId { get; set; }
            public string HotlineNumber { get; set; } = string.Empty;
            public string MobileNumber { get; set; } = string.Empty;
            public string? AgentName { get; set; }
            public int PriorityOrder { get; set; }
            public bool IsActive { get; set; }
        }

        public class MissedCallDto
        {
            public long CallLogId { get; set; }
            public string CallerNumber { get; set; } = string.Empty;
            public string? AgentMobile { get; set; }
            public DateTime QueueStartTime { get; set; }
            public int WaitSeconds { get; set; }
            public string? CallbackStatus { get; set; }
            public int CallbackAttempts { get; set; }
            public string? CustomerName { get; set; }
            public string? AreaZone { get; set; }
            public string? ProductSummary { get; set; }
        }

        public class PartialMatchDto
        {
            public string PhoneNumber { get; set; } = string.Empty;
            public string? CustomerName { get; set; }
            public string? AreaZone { get; set; }
        }

        public class CustomerDto
        {
            public int CustomerId { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string PrimaryPhone { get; set; } = string.Empty;
            public string? AlternatePhone { get; set; }
            public string? Address { get; set; }
            public string? AreaZone { get; set; }
        }

        public class AssetDto
        {
            public int AssetId { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public DateTime? PurchaseDate { get; set; }
            public DateTime? WarrantyEndDate { get; set; }
            public bool IsInWarranty { get; set; }
        }

        public class ComplaintHistoryDto
        {
            public string TicketNo { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public string IssueCategory { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? RecordingFilePath { get; set; }
        }



        public class StartCallRequest
        {
            public string CallerNumber { get; set; } = string.Empty;
            public string AgentMobile { get; set; } = string.Empty;
        }

        public class EndCallRequest
        {
            public long CallLogId { get; set; }
            public string? CallerNumber { get; set; }
            public string? AgentMobile { get; set; }
            public int DurationSeconds { get; set; }
        }

        public class QuickRegisterRequest
        {
            public long CallLogId { get; set; }
            public string PrimaryPhone { get; set; } = string.Empty;
            public string AreaZone { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string? ProductModel { get; set; }
            public string? SerialNumber { get; set; }
        }

        public class LinkSerialRequest
        {
            public string PhoneNumber { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
        }

        public class CallbackAttemptRequest
        {
            public long CallLogId { get; set; }
            public bool Answered { get; set; }
        }
    }
}