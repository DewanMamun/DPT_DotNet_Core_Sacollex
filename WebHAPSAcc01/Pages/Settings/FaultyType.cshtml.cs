using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class FaultyTypeModel : PageModel
    {
        private readonly IConfiguration _config;

        public FaultyTypeModel(IConfiguration config)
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
            var list = new List<FaultyTypeDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT FaultyTypeID, FaultyTypeName
                    FROM [dbo].[JobCardFaultyType]
                    ORDER BY FaultyTypeID";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new FaultyTypeDto
                    {
                        FaultyTypeID = reader["FaultyTypeID"]?.ToString(),
                        FaultyTypeName = reader["FaultyTypeName"]?.ToString()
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<FaultyTypeDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
            {
                return BadRequest("No data received.");
            }

            var item = paraMeter[0];
            var faultyTypeId = item.FaultyTypeID?.Trim();
            var faultyTypeName = item.FaultyTypeName?.Trim();
            var originalId = item.OriginalFaultyTypeID?.Trim();

            if (string.IsNullOrWhiteSpace(faultyTypeId) || string.IsNullOrWhiteSpace(faultyTypeName))
            {
                return BadRequest("Faulty Type ID and Faulty Type Name are required.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (!string.IsNullOrWhiteSpace(originalId))
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardFaultyType]
                        SET FaultyTypeName = @FaultyTypeName
                        WHERE FaultyTypeID = @OriginalFaultyTypeID";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@FaultyTypeName", faultyTypeName);
                    cmd.Parameters.AddWithValue("@OriginalFaultyTypeID", originalId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        return NotFound("Record not found for update.");
                    }

                    return new JsonResult(new { success = true, message = "Faulty Type updated successfully!" });
                }

                // INSERT MODE
                const string checkSql = "SELECT COUNT(1) FROM [dbo].[JobCardFaultyType] WHERE FaultyTypeID = @FaultyTypeID";
                await using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@FaultyTypeID", faultyTypeId);
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (exists > 0)
                    {
                        return BadRequest($"Faulty Type ID '{faultyTypeId}' already exists.");
                    }
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardFaultyType] (FaultyTypeID, FaultyTypeName)
                    VALUES (@FaultyTypeID, @FaultyTypeName)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@FaultyTypeID", faultyTypeId);
                    cmd.Parameters.AddWithValue("@FaultyTypeName", faultyTypeName);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Faulty Type saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] FaultyTypeDto? model)
        {
            var faultyTypeId = model?.FaultyTypeID?.Trim();
            if (string.IsNullOrWhiteSpace(faultyTypeId))
            {
                return BadRequest("Invalid Faulty Type ID.");
            }

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardFaultyType] WHERE FaultyTypeID = @FaultyTypeID";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@FaultyTypeID", faultyTypeId);

                await conn.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound("Faulty Type record not found.");
                }

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class FaultyTypeDto
        {
            public string? OriginalFaultyTypeID { get; set; }
            public string? FaultyTypeID { get; set; }
            public string? FaultyTypeName { get; set; }
        }
    }
}