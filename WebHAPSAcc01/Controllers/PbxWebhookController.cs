using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using WebSacollex.Hubs;

namespace WebSacollex.Controllers
{
    [AllowAnonymous]
    [Route("api/pbx")]
    [ApiController]
    public class PbxWebhookController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IHubContext<CallCenterHub> _hub;

        public PbxWebhookController(IConfiguration config, IHubContext<CallCenterHub> hub)
        {
            _config = config;
            _hub = hub;
        }

        private SqlConnection GetConn() => new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        [HttpPost("incoming")]
        public async Task<IActionResult> OnIncomingCall([FromBody] PbxCallEventDto dto)
        {
            using var conn = GetConn();
            string cleanPhone = NormalizePhone(dto.CallerNumber);

            if (string.IsNullOrWhiteSpace(cleanPhone))
                return BadRequest(new { message = "CallerNumber is required." });

            var customerId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 CustomerId FROM dbo.CC_Customers WHERE PrimaryPhone = @Phone OR AlternatePhone = @Phone",
                new { Phone = cleanPhone });

            string callRef = string.IsNullOrWhiteSpace(dto.ExternalCallRef)
                ? $"SIM-{DateTime.Now:yyyyMMddHHmmss}"
                : dto.ExternalCallRef.Trim();

            long callLogId = await conn.QuerySingleAsync<long>(@"
                INSERT INTO dbo.CC_CallLogs 
                    (ExternalCallRef, CallerNumber, CustomerId, DeskExtension, CallStatus, QueueStartTime, AnswerTime)
                VALUES 
                    (@Ref, @Phone, @CustId, 'SIM-DESK', 'InProgress', GETDATE(), GETDATE());
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                new { Ref = callRef, Phone = cleanPhone, CustId = customerId });

            await _hub.Clients.All.SendAsync("IncomingCallScreenPop", new
            {
                callLogId = callLogId,
                externalCallRef = callRef,
                callerNumber = cleanPhone
            });

            await BroadcastQueueUpdate(conn);

            return Ok(new { callLogId, externalCallRef = callRef, callerNumber = cleanPhone });
        }

        private async Task BroadcastQueueUpdate(SqlConnection conn)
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

        private static string NormalizePhone(string? phone) =>
            new string((phone ?? "").Where(char.IsDigit).ToArray());
    }

    public class PbxCallEventDto
    {
        public string? ExternalCallRef { get; set; }
        public string CallerNumber { get; set; } = "";
        public string? Extension { get; set; }
    }
}