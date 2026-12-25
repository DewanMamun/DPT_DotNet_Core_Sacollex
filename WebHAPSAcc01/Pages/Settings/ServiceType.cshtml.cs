using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class ServiceTypeModel : PageModel
    {
        private readonly IConfiguration _config;

        public ServiceTypeModel(IConfiguration config)
        {
            _config = config;
        }

        public void OnGet()
        {
            var username = HttpContext.Session.GetString("Username");
            ViewData["User"] = username;
        }

        private string GetConnectionString() =>
            _config.GetConnectionString("MyConnectionSting")
            ?? throw new InvalidOperationException("Connection string 'MyConnectionSting' is missing.");

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<ServiceTypeDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT ServiceTypeID, ServiceTypeName
                    FROM [dbo].[JobCardServiceType]
                    ORDER BY ServiceTypeID";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new ServiceTypeDto
                    {
                        ServiceTypeID = reader["ServiceTypeID"]?.ToString(),
                        ServiceTypeName = reader["ServiceTypeName"]?.ToString()
                    });
                }

                return new JsonResult(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error loading data: " + ex.Message);
            }
        }

        // CREATE & UPDATE: ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<ServiceTypeDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];
            var serviceTypeId = item.ServiceTypeID?.Trim();
            var serviceTypeName = item.ServiceTypeName?.Trim();
            var originalId = item.OriginalServiceTypeID?.Trim();

            if (string.IsNullOrWhiteSpace(serviceTypeId) || string.IsNullOrWhiteSpace(serviceTypeName))
            {
                return BadRequest("Service Type ID and Service Type Name are required.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (!string.IsNullOrWhiteSpace(originalId))
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardServiceType]
                        SET ServiceTypeName = @ServiceTypeName
                        WHERE ServiceTypeID = @OriginalServiceTypeID";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@ServiceTypeName", serviceTypeName);
                    cmd.Parameters.AddWithValue("@OriginalServiceTypeID", originalId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return NotFound("Record not found for update.");
                    }

                    return new JsonResult(new { success = true, message = "Service Type updated successfully!" });
                }

                // INSERT MODE
                const string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardServiceType] WHERE ServiceTypeID = @ServiceTypeID";
                await using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@ServiceTypeID", serviceTypeId);
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Service Type ID '{serviceTypeId}' already exists.");
                    }
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardServiceType] (ServiceTypeID, ServiceTypeName)
                    VALUES (@ServiceTypeID, @ServiceTypeName)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@ServiceTypeID", serviceTypeId);
                    cmd.Parameters.AddWithValue("@ServiceTypeName", serviceTypeName);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Service Type saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] ServiceTypeDto? model)
        {
            var serviceTypeId = model?.ServiceTypeID?.Trim();
            if (string.IsNullOrWhiteSpace(serviceTypeId))
            {
                return BadRequest("Invalid Service Type ID.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardServiceType] WHERE ServiceTypeID = @ServiceTypeID";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@ServiceTypeID", serviceTypeId);

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound("Service Type record not found.");
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class ServiceTypeDto
        {
            public string? OriginalServiceTypeID { get; set; }
            public string? ServiceTypeID { get; set; }
            public string? ServiceTypeName { get; set; }
        }
    }
}