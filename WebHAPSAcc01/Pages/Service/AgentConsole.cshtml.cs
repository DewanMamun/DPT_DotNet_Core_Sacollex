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



        public async Task OnGetAsync()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

            branchList = await LoadBranchesAsync();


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






    }
}