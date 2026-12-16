using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebSacollex.Pages.Settings
{
    public class VehicleTypeModel : PageModel
    {
        private readonly IConfiguration _config;

        public VehicleTypeModel(IConfiguration config)
        {
            _config = config;
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_config.GetConnectionString("MyConnectionSting"));

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<VehicleTypeDto>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    string sql = "SELECT VehicleTypeID, VehicleTypeName FROM [dbo].[JobCardVehicleType] ORDER BY VehicleTypeID";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new VehicleTypeDto
                                {
                                    VehicleTypeID = reader["VehicleTypeID"]?.ToString(),
                                    VehicleTypeName = reader["VehicleTypeName"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return new JsonResult(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error loading data: " + ex.Message);
            }
        }

        // CREATE & UPDATE: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<VehicleTypeDto> paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];

            if (string.IsNullOrWhiteSpace(item.VehicleTypeID) || string.IsNullOrWhiteSpace(item.VehicleTypeName))
            {
                return BadRequest("Vehicle Type ID and Vehicle Type Name are required.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionSting")))
                {
                    await conn.OpenAsync();

                    // UPDATE MODE
                    if (!string.IsNullOrWhiteSpace(item.OriginalVehicleTypeID))
                    {
                        string updateSql = @"
                            UPDATE [dbo].[JobCardVehicleType]
                            SET VehicleTypeName = @VehicleTypeName
                            WHERE VehicleTypeID = @OriginalVehicleTypeID";

                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@VehicleTypeName", item.VehicleTypeName.Trim());
                            cmd.Parameters.AddWithValue("@OriginalVehicleTypeID", item.OriginalVehicleTypeID.Trim());

                            int rowsAffected = await cmd.ExecuteNonQueryAsync();
                            if (rowsAffected == 0)
                            {
                                return NotFound("Record not found for update.");
                            }
                        }

                        return new JsonResult(new { success = true, message = "Vehicle Type updated successfully!" });
                    }
                    // INSERT MODE
                    else
                    {
                        string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardVehicleType] WHERE VehicleTypeID = @VehicleTypeID";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@VehicleTypeID", item.VehicleTypeID.Trim());
                            int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                            if (exists > 0)
                            {
                                return BadRequest($"Vehicle Type ID '{item.VehicleTypeID}' already exists.");
                            }
                        }

                        string insertSql = @"
                            INSERT INTO [dbo].[JobCardVehicleType] (VehicleTypeID, VehicleTypeName)
                            VALUES (@VehicleTypeID, @VehicleTypeName)";

                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@VehicleTypeID", item.VehicleTypeID.Trim());
                            cmd.Parameters.AddWithValue("@VehicleTypeName", item.VehicleTypeName.Trim());
                            await cmd.ExecuteNonQueryAsync();
                        }

                        return new JsonResult(new { success = true, message = "Vehicle Type saved successfully!" });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] VehicleTypeDto model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.VehicleTypeID))
            {
                return BadRequest("Invalid Vehicle Type ID.");
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("MyConnectionString")))
                {
                    string deleteSql = "DELETE FROM [dbo].[JobCardVehicleType] WHERE VehicleTypeID = @VehicleTypeID";
                    using (SqlCommand cmd = new SqlCommand(deleteSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@VehicleTypeID", model.VehicleTypeID.Trim());
                        await conn.OpenAsync();
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound("Vehicle Type record not found.");
                        }
                    }
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class VehicleTypeDto
        {
            public string? OriginalVehicleTypeID { get; set; }
            public string? VehicleTypeID { get; set; }
            public string? VehicleTypeName { get; set; }
        }










    }
}
