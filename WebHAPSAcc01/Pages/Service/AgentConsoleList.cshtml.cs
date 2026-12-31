using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace WebSacollex.Pages.Service
{
    public class AgentConsoleListModel : PageModel
    {
        private readonly IConfiguration _config;

        public AgentConsoleListModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        public async Task OnGetAsync()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            PendingJobList = await LoadPendingJobAsync();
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

        public async Task<List<PendingJob>> LoadPendingJobAsync(CancellationToken cancellationToken = default)
        {
            var pendingJobs = new List<PendingJob>();

            var username = HttpContext.Session.GetString("Username");
            var userLevel = FindUserLevel(username);

            string query = "";

            if (userLevel == "Level-06")
            {
                query = @"
                    SELECT TOP (100) JobNo, CustomerMobile AS PrimaryPhone, CustomerName, TechnicianName, Barcode AS SerialNumber, JobStatus AS Status
                    FROM dbo.JobCard
                    WHERE (JobStatus = 'Open')
                    ORDER BY JobNo";
            }
            else
            {
                query = @"
                    SELECT TOP (100) JobNo, CustomerMobile AS PrimaryPhone, CustomerName, TechnicianName, Barcode AS SerialNumber, JobStatus AS Status
                    FROM dbo.JobCard
                    WHERE (JobStatus = 'Open') AND (TechnicianName = @UserName)
                    ORDER BY JobNo";
            }

            await using var conn = (SqlConnection)CreateConnection();
            await using var cmd = new SqlCommand(query, conn);

            if (userLevel != "Level-06")
            {
                cmd.Parameters.AddWithValue("@UserName", username ?? "");
            }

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









    }


}
