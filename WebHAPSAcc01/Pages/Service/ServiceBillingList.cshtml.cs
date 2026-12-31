using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Service
{
    public class ServiceBillingListModel : PageModel
    {
        private readonly IConfiguration _config;

        public ServiceBillingListModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));
        public async Task OnGetAsync( DateTime? fromDate = null, DateTime? toDate = null,
                                    CancellationToken cancellationToken = default)
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            var start = (fromDate ?? DateTime.Today).Date;
            var endExclusive = (toDate ?? start).Date.AddDays(1);

            PendingJobList = await LoadPendingJobAsync(
                startDate: start,
                endDateExclusive: endExclusive,
                cancellationToken: cancellationToken);
        }


        // This method is used to fetch pending jobs as JSON for AJAX calls
        public async Task<JsonResult> OnGetPendingJobsAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            var start = (fromDate ?? DateTime.Today).Date;
            var endExclusive = (toDate ?? start).Date.AddDays(1);

            var jobs = await LoadPendingJobAsync(
                startDate: start,
                endDateExclusive: endExclusive,
                cancellationToken: cancellationToken);

            return new JsonResult(jobs);
        }

        public List<PendingJob> PendingJobList { get; set; } = new();

        public class PendingJob
        {
            public string JobNo { get; set; } = string.Empty;
            public string PrimaryPhone { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string TechnicianName { get; set; } = string.Empty;
            public string SerialNumber { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        public async Task<List<PendingJob>> LoadPendingJobAsync(
            CancellationToken cancellationToken = default,
            DateTime? startDate = null,
            DateTime? endDateExclusive = null)
        {
            var pendingJobs = new List<PendingJob>();

            var username = HttpContext.Session.GetString("Username");
            var userLevel = FindUserLevel(username);

            string query = "";

            if (userLevel == "Level-06")
            {
                query = @"
                                 SELECT     TOP (100) JobNo, CustomerMobile AS PrimaryPhone, CustomerName, TechnicianName, Barcode AS SerialNumber, JobStatus AS Status, ReceivedDateTime
                            FROM         dbo.JobCard
                            WHERE     (JobStatus IN ('Open', 'Close')) AND (ReceivedDateTime >= @FromDate) AND (ReceivedDateTime < @ToDateExclusive)
                            ORDER BY JobNo";
            }
            else
            {
                query = @"
                                 SELECT     TOP (100) JobNo, CustomerMobile AS PrimaryPhone, CustomerName, TechnicianName, Barcode AS SerialNumber, JobStatus AS Status, ReceivedDateTime
                            FROM         dbo.JobCard
                            WHERE     (JobStatus IN ('Open', 'Close')) AND (ReceivedDateTime >= @FromDate) AND (ReceivedDateTime < @ToDateExclusive) AND (TechnicianName = @UserName)
                            ORDER BY JobNo";
            }
                       

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            if (userLevel != "Level-06")
            {
                cmd.Parameters.AddWithValue("@UserName", username ?? "");
            }

            var effectiveStart = (startDate ?? DateTime.Today).Date;
            var effectiveEndExclusive = endDateExclusive ?? effectiveStart.AddDays(1);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = effectiveStart;
            cmd.Parameters.Add("@ToDateExclusive", SqlDbType.DateTime).Value = effectiveEndExclusive;

            await conn.OpenAsync(cancellationToken);
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);

            int jobNoOrd = reader.GetOrdinal("JobNo");
            int phoneOrd = reader.GetOrdinal("PrimaryPhone");
            int customerNameOrd = reader.GetOrdinal("CustomerName");
            int technicianNameOrd = reader.GetOrdinal("TechnicianName");
            int serialNumberOrd = reader.GetOrdinal("SerialNumber");
            int statusOrd = reader.GetOrdinal("Status");

            while (await reader.ReadAsync(cancellationToken))
            {
                pendingJobs.Add(new PendingJob
                {
                    JobNo = reader.IsDBNull(jobNoOrd) ? string.Empty : reader[jobNoOrd]?.ToString() ?? string.Empty,
                    PrimaryPhone = reader.IsDBNull(phoneOrd) ? string.Empty : reader[phoneOrd]?.ToString() ?? string.Empty,
                    CustomerName = reader.IsDBNull(customerNameOrd) ? string.Empty : reader[customerNameOrd]?.ToString() ?? string.Empty,
                    TechnicianName = reader.IsDBNull(technicianNameOrd) ? string.Empty : reader[technicianNameOrd]?.ToString() ?? string.Empty,
                    SerialNumber = reader.IsDBNull(serialNumberOrd) ? string.Empty : reader[serialNumberOrd]?.ToString() ?? string.Empty,
                    Status = reader.IsDBNull(statusOrd) ? string.Empty : reader[statusOrd]?.ToString() ?? string.Empty
                });
            }

            return pendingJobs;
        }


        public string FindUserLevel(string UserName)
        {
            string myUserName = null;

            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                string query = "SELECT     UserLevel, UserName  FROM   dbo.TBLCOM110070300  WHERE  (UserName =  @UserName)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserName", UserName);

                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        myUserName = Convert.ToString(result);
                    }
                }
            }

            return myUserName;
        }



        public class DeleteBatteryRequest
        {
            public string? JobNo { get; set; }
        }

        public async Task<IActionResult> OnPostDeleteBatteryDetailsAsync([FromBody] DeleteBatteryRequest? request)
        {
            var cleanJobNo = request?.JobNo?.Trim();
            if (string.IsNullOrWhiteSpace(cleanJobNo))
            {
                return BadRequest(new { success = false, message = "JobNo is required to delete battery details." });
            }

            const string deleteSql = @"
                        DELETE FROM dbo.TBLACC110050510 WHERE [Ref] = @JobNo;
                        DELETE FROM dbo.TBLSTC7000252144 WHERE [Ref] = @JobNo;
                        DELETE FROM dbo.JobCard WHERE [JobNo] = @JobNo;
                        DELETE FROM dbo.JobCardBatteryDetail WHERE [JobNo] = @JobNo;
                        DELETE FROM dbo.JobCardIPSSolarBatteryDetail WHERE [JobNo] = @JobNo;
                        DELETE FROM dbo.JobCardLiIonBatteryDetail WHERE [JobNo] = @JobNo;";

            var connectionString = _config.GetConnectionString("MyConnectionSting"); // check your key spelling
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(500, new { success = false, message = "Database connection string is missing." });
            }

            await using var con = new SqlConnection(connectionString);
            await con.OpenAsync();

            await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

            try
            {
                int deletedRows;

                await using (var cmd = new SqlCommand(deleteSql, con, tx))
                {
                    cmd.Parameters.Add("@JobNo", SqlDbType.VarChar, 50).Value = cleanJobNo;
                    deletedRows = await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();

                return new JsonResult(new
                {
                    success = true,
                    deletedRows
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

                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error deleting battery details: {ex.Message}"
                });
            }
        }





    }
}
