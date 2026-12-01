using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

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


        [BindProperty]
        public List<int> SelectedComplainTypeIds { get; set; } = new();

        public void OnGet()
        {
        }
    }
}
