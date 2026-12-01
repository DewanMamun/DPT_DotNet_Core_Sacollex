using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using WebSacollex.Hubs;

namespace WebSacollex.Controllers
{
    [AllowAnonymous]
    [Route("api/brilliant")]
    [ApiController]
    public class BrilliantWebhookController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IHubContext<CallCenterHub> _hub;

        private const string PrimaryPbxNumber = "09658695899";
        private const string LegacyAppNumber = "8809658683577";

        public BrilliantWebhookController(IConfiguration config, IHubContext<CallCenterHub> hub)
        {
            _config = config;
            _hub = hub;
        }

        private SqlConnection GetConn() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [HttpPost("webhook")]
        [HttpGet("webhook")]
        public async Task<IActionResult> HandleCallEvent(
            [FromBody] BrilliantCallPayload? body,
            [FromQuery] string? callerNumber,
            [FromQuery] string? hotlineNumber,
            [FromQuery] string? callRef,
            [FromQuery] string? eventType,
            [FromQuery] string? recordingUrl,
            [FromQuery] int? durationSeconds)
        {
            string rawCaller = body?.CallerNumber
                ?? body?.From
                ?? body?.Cli
                ?? callerNumber
                ?? Request.Form.FirstOrDefault(f =>
                    f.Key.Equals("callerNumber", StringComparison.OrdinalIgnoreCase) ||
                    f.Key.Equals("from", StringComparison.OrdinalIgnoreCase) ||
                    f.Key.Equals("cli", StringComparison.OrdinalIgnoreCase)).Value.ToString();

            string cleanCaller = NormalizeBdPhone(rawCaller);
            if (string.IsNullOrWhiteSpace(cleanCaller))
                return BadRequest(new { success = false, message = "Caller number is required." });

            string cleanHotline = NormalizeBdPhone(body?.HotlineNumber ?? hotlineNumber ?? PrimaryPbxNumber);
            if (string.IsNullOrWhiteSpace(cleanHotline))
                cleanHotline = PrimaryPbxNumber;

            string refCode = body?.CallRef
                ?? body?.CallId
                ?? callRef
                ?? $"BR-{DateTime.Now:yyyyMMddHHmmssfff}";

            string evt = (body?.EventType ?? body?.Status ?? eventType ?? "incoming").Trim().ToLowerInvariant();
            string? recUrl = body?.RecordingUrl ?? recordingUrl;
            int dur = body?.DurationSeconds ?? durationSeconds ?? 0;

            using var conn = GetConn();

            var divertNumbers = (await conn.QueryAsync<string>(@"
                SELECT MobileNumber
                FROM dbo.CC_DivertNumbers
                WHERE IsActive = 1 AND HotlineNumber IN (@H1, @H2, @H3)
                ORDER BY PriorityOrder ASC, DivertId ASC",
                new { H1 = cleanHotline, H2 = PrimaryPbxNumber, H3 = LegacyAppNumber })).ToList();

            if (!divertNumbers.Any())
                divertNumbers.Add("01716199557");

            var customerId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 CustomerId FROM dbo.CC_Customers WHERE PrimaryPhone = @Phone OR AlternatePhone = @Phone",
                new { Phone = cleanCaller });

            if (evt == "hangup" || evt == "completed" || evt == "missed")
            {
                bool missed = evt == "missed" || dur == 0;
                string status = missed ? "Missed" : "Completed";
                string? callbackStatus = missed ? "Pending" : null;

                int updated = await conn.ExecuteAsync(@"
                    UPDATE dbo.CC_CallLogs
                    SET CallStatus = @Status,
                        CallbackStatus = ISNULL(@CallbackStatus, CallbackStatus),
                        EndTime = GETDATE(),
                        DurationSeconds = CASE WHEN @Dur > 0 THEN @Dur ELSE DATEDIFF(SECOND, QueueStartTime, GETDATE()) END,
                        RecordingFilePath = ISNULL(@RecUrl, RecordingFilePath)
                    WHERE ExternalCallRef = @Ref",
                    new { Status = status, CallbackStatus = callbackStatus, Dur = dur, RecUrl = recUrl, Ref = refCode });

                if (updated == 0)
                {
                    await conn.ExecuteAsync(@"
                        INSERT INTO dbo.CC_CallLogs
                            (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, CallStatus, QueueStartTime, EndTime, DurationSeconds, RecordingFilePath, CallbackStatus)
                        VALUES
                            (@Ref, @Phone, @CustId, @Desk, @Status, GETDATE(), GETDATE(), @Dur, @RecUrl, @CallbackStatus)",
                        new
                        {
                            Ref = refCode,
                            Phone = cleanCaller,
                            CustId = customerId,
                            Desk = divertNumbers.First(),
                            Status = status,
                            Dur = dur,
                            RecUrl = recUrl,
                            CallbackStatus = callbackStatus
                        });
                }

                await BroadcastQueue(conn);
                return Ok(new { success = true, callRef = refCode, status, divertedTo = divertNumbers });
            }

            long callLogId = await conn.QuerySingleAsync<long>(@"
                INSERT INTO dbo.CC_CallLogs
                    (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, CallStatus, QueueStartTime, AnswerTime)
                VALUES
                    (@Ref, @Phone, @CustId, @Desk, 'InProgress', GETDATE(), GETDATE());
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                new
                {
                    Ref = refCode,
                    Phone = cleanCaller,
                    CustId = customerId,
                    Desk = string.Join(", ", divertNumbers)
                });

            await _hub.Clients.All.SendAsync("IncomingCallScreenPop", new
            {
                callLogId = callLogId,
                externalCallRef = refCode,
                callerNumber = cleanCaller,
                hotlineNumber = cleanHotline,
                divertNumbers = divertNumbers
            });

            await BroadcastQueue(conn);

            return Ok(new
            {
                success = true,
                callLogId,
                externalCallRef = refCode,
                callerNumber = cleanCaller,
                hotlineNumber = cleanHotline,
                divertedTo = divertNumbers
            });
        }

        private async Task BroadcastQueue(SqlConnection conn)
        {
            var waitingList = await conn.QueryAsync<dynamic>(@"
                SELECT c.CallLogId, c.CallerNumber, ISNULL(cust.CustomerName, 'Unregistered') AS CustomerName,
                       DATEDIFF(SECOND, c.QueueStartTime, GETDATE()) AS WaitSeconds
                FROM dbo.CC_CallLogs c
                LEFT JOIN dbo.CC_Customers cust ON c.CustomerId = cust.CustomerId
                WHERE c.CallStatus = 'Waiting'
                ORDER BY c.QueueStartTime ASC");

            await _hub.Clients.All.SendAsync("QueueUpdated", waitingList);
        }

        private static string NormalizeBdPhone(string? phone)
        {
            string digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
            if (digits.StartsWith("880") && digits.Length == 13)
                return "0" + digits.Substring(3);
            return digits;
        }
    }

    public class BrilliantCallPayload
    {
        public string? CallerNumber { get; set; }
        public string? From { get; set; }
        public string? Cli { get; set; }
        public string? HotlineNumber { get; set; }
        public string? CallRef { get; set; }
        public string? CallId { get; set; }
        public string? EventType { get; set; }
        public string? Status { get; set; }
        public string? RecordingUrl { get; set; }
        public int? DurationSeconds { get; set; }
    }
}