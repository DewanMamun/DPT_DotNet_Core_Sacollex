using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Home
{
    public class ApprovalTaskModel : PageModel
    {
        private readonly ILogger<ApprovalTaskModel> _logger;
        private readonly IConfiguration _configuration;

        public ApprovalTaskModel(ILogger<ApprovalTaskModel> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        [BindProperty(SupportsGet = true)]
        public string MenuName { get; set; }

        public string User { get; set; }

        public List<ApprovalTaskItem> TaskList { get; set; } = new();

        public class ApprovalTaskItem
        {
            public string Stages { get; set; }
            public string StagesName { get; set; }
        }

        // Single handler for HTTP GET requests
        public async Task<IActionResult> OnGetAsync()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            User = username;
            ViewData["User"] = username;

            // 2. loading stages if MenuName is provided
            if (!string.IsNullOrEmpty(MenuName))
            {
                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    string query = @"SELECT     Stages, CASE WHEN StageName IS NULL THEN Stages ELSE StageName END AS StageName, DocumentType
                                    FROM         dbo.comDocumentStage
                                    WHERE     (StageName = @StageName) AND (DocumentType = @DocumentType)";

                    using (var command = new SqlCommand(query, conn))
                    {
                        command.Parameters.AddWithValue("@StageName", MenuName);
                        command.Parameters.AddWithValue("@DocumentType", "Tour Expenses");

                        await conn.OpenAsync();

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var taskItem = new ApprovalTaskItem
                                {
                                   
                                    Stages = reader.GetString("Stages"),
                                    StagesName = reader.GetString("StageName")
                                };

                                TaskList.Add(taskItem);
                            }
                        }
                    }
                }
            }

            return Page();
        }









    }
}