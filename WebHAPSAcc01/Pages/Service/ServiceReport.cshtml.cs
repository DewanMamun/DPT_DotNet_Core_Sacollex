using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebSacollex.Pages.Service
{
    public class ServiceReportModel : PageModel
    {
        public void OnGet()
        {
            // 1. Session check
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;

        }
    }
}
