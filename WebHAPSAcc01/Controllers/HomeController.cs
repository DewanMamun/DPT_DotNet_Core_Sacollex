using Microsoft.AspNetCore.Http; // Needed for session
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Diagnostics;
using WebHAPSAcc01.Models;
using WebSacollex.Models;

namespace WebHAPSAcc01.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, IConfiguration Configuration)
        {
            _logger = logger;
            _configuration = Configuration;
        }


        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Index()
        {

           
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;

            //**** End of Seession Username ****

            return View();

        }


        public   List<MenuItem> GetAllMenuItems()
        {
            List<MenuItem> ListOfMenuItems = new List<MenuItem>();


            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                SqlCommand cmd = new SqlCommand("Select * from MenuItems where GRType = 'AH'", con);
                cmd.CommandType = CommandType.Text;
                con.Open();
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {

                    MenuItem MyMenuItems = new MenuItem();
                    MyMenuItems.Id = Convert.ToInt32(rdr["Id"]);
                    MyMenuItems.ItemName = rdr["ItemName"].ToString();
                    MyMenuItems.PrId = Convert.ToInt32(rdr["PrId"]);
                    MyMenuItems.Pages = rdr["Pages"].ToString();
                    MyMenuItems.UserName = rdr["UserName"].ToString();
                    ListOfMenuItems.Add(MyMenuItems);
                }
                con.Close();



            }



            return ListOfMenuItems;
        }



        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }



        [HttpPost]
        public IActionResult Login(LoginModel model)
        {
            if (ModelState.IsValid)
            {

                using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM TBLCOM110070300 WHERE Username COLLATE Latin1_General_CS_AS = @Username AND Password=@Password";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", model.Username);
                        cmd.Parameters.AddWithValue("@Password", model.Password); // ⚠ In real apps, use hashing!

                        int count = (int)cmd.ExecuteScalar();
                        if (count > 0)
                        {
                            // ✅ Login success
                            TempData["Message"] = "Login Successful!";

                            // Inside POST Login action after successful login:
                            HttpContext.Session.SetString("Username", model.Username); //This is require for session
                            return RedirectToAction("Index");

                    

                        }
                        else
                        {
                            ModelState.AddModelError("", "Invalid Username or Password");
                        }
                    }
                }
            }
            return View(model);
        }




        [HttpGet("Home/ApprovalTemplate")]
        public IActionResult ApprovalTemplate()
        {
            //**** This code is for session user name carry ****
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login"); // Redirect if not logged in
            }

            ViewBag.User = username;



            //ViewData["Msg"] = string.Format(AccVchlList.myRefFieldColl);

            return View("ApprovalTemplate");


        }


        [HttpPost]
        public IActionResult SaveApprovalStages([FromBody] List<SaveApprovalStageDto> model)
        {
            if (model == null || !model.Any())
                return BadRequest("No items received.");

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                // SQL Upsert Logic: Updates StageName if (DocumentType + Stages) match, otherwise Inserts a new row.
                string query = @"
                            IF EXISTS (SELECT 1 FROM comDocumentStage WHERE DocumentType = @DocumentType AND Stages = @Stages)
                                BEGIN
                                    UPDATE comDocumentStage
                                    SET StageName = @StageName
                                    WHERE DocumentType = @DocumentType AND Stages = @Stages
                                END
                            ELSE
                                BEGIN
                                    INSERT INTO comDocumentStage (DocumentType, Stages, StageName)
                                    VALUES (@DocumentType, @Stages, @StageName)
                                END";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    foreach (var item in model)
                    {
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add("@DocumentType", SqlDbType.NChar).Value = (object)item.DocumentType ?? DBNull.Value;
                        cmd.Parameters.Add("@Stages", SqlDbType.NChar).Value = (object)item.Stages ?? DBNull.Value;
                        cmd.Parameters.Add("@StageName", SqlDbType.NChar).Value = (object)item.StageName ?? DBNull.Value;

                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return Ok(new { success = true, message = "Saved/Updated successfully!" });
        }

        [HttpGet]
        public IActionResult GetApprovalStages(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                return BadRequest("Document type is required.");
            }

            var stagesList = new List<SaveApprovalStageDto>();

            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("MyConnectionSting")))
            {
                conn.Open();

                // Replaced TRIM() with RTRIM(LTRIM()) for compatibility with SQL Server 2016 and earlier
                string query = @"SELECT DocumentType, Stages, StageName 
                        FROM comDocumentStage 
                        WHERE RTRIM(LTRIM(DocumentType)) = RTRIM(LTRIM(@DocumentType))";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@DocumentType", SqlDbType.NChar).Value = documentType.Trim();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            stagesList.Add(new SaveApprovalStageDto
                            {
                                DocumentType = reader["DocumentType"]?.ToString()?.Trim(),
                                Stages = reader["Stages"]?.ToString()?.Trim(),
                                StageName = reader["StageName"]?.ToString()?.Trim()
                            });
                        }
                    }
                }
            }

            return Ok(stagesList);
        }





        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }






    }
}
