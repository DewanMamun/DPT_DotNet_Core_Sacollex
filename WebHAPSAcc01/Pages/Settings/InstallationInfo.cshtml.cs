using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class InstallationInfoModel : PageModel
    {
        private static readonly HashSet<string> AllowedProducts = new(StringComparer.OrdinalIgnoreCase)
        {
            "IPS"
        };

        private static readonly HashSet<string> AllowedBrands = new(StringComparer.OrdinalIgnoreCase)
        {
            "Luminous", "Tandhan", "Livguard"
        };

        private readonly IConfiguration _config;

        public InstallationInfoModel(IConfiguration config)
        {
            _config = config;
        }

        public void OnGet()
        {
            ViewData["User"] = HttpContext.Session.GetString("Username");
        }

        private string GetConnectionString() =>
            _config.GetConnectionString("MyConnectionSting")
            ?? throw new InvalidOperationException("Connection string 'MyConnectionSting' is missing.");

        // READ: ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var list = new List<InstallationChargeDto>();

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string sql = @"
                    SELECT SL, Product, Brand, CapacityRange, InstallationCharge, OpeningCharge, FittingCharge
                    FROM [dbo].[JobCardInstallationCharge]
                    ORDER BY ISNULL(SL, 999999), Brand, CapacityRange";

                await using var cmd = new SqlCommand(sql, conn);
                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new InstallationChargeDto
                    {
                        SL = reader["SL"] == DBNull.Value ? null : Convert.ToInt32(reader["SL"]),
                        Product = reader["Product"]?.ToString(),
                        Brand = reader["Brand"]?.ToString(),
                        CapacityRange = reader["CapacityRange"]?.ToString(),
                        InstallationCharge = reader["InstallationCharge"] == DBNull.Value ? 0 : Convert.ToDouble(reader["InstallationCharge"]),
                        OpeningCharge = reader["OpeningCharge"] == DBNull.Value ? 0 : Convert.ToDouble(reader["OpeningCharge"]),
                        FittingCharge = reader["FittingCharge"] == DBNull.Value ? 0 : Convert.ToDouble(reader["FittingCharge"])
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
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<InstallationChargeDto>? paraMeter)
        {
            if (paraMeter == null || paraMeter.Count == 0)
                return BadRequest("No data received.");

            var item = paraMeter[0];
            var product = item.Product?.Trim();
            var brand = item.Brand?.Trim();
            var capacityRange = item.CapacityRange?.Trim();

            if (string.IsNullOrWhiteSpace(product) || !AllowedProducts.Contains(product))
                return BadRequest("Invalid Product selection.");

            if (string.IsNullOrWhiteSpace(brand) || !AllowedBrands.Contains(brand))
                return BadRequest("Invalid Brand selection.");

            if (string.IsNullOrWhiteSpace(capacityRange))
                return BadRequest("Capacity Range is required.");

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                await conn.OpenAsync();

                // UPDATE MODE
                if (item.SL.HasValue && item.SL.Value > 0)
                {
                    const string updateSql = @"
                        UPDATE [dbo].[JobCardInstallationCharge]
                        SET Product = @Product,
                            Brand = @Brand,
                            CapacityRange = @CapacityRange,
                            InstallationCharge = @InstallationCharge,
                            OpeningCharge = @OpeningCharge,
                            FittingCharge = @FittingCharge
                        WHERE SL = @SL";

                    await using var cmd = new SqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@SL", item.SL.Value);
                    cmd.Parameters.AddWithValue("@Product", product);
                    cmd.Parameters.AddWithValue("@Brand", brand);
                    cmd.Parameters.AddWithValue("@CapacityRange", capacityRange);
                    cmd.Parameters.AddWithValue("@InstallationCharge", item.InstallationCharge);
                    cmd.Parameters.AddWithValue("@OpeningCharge", item.OpeningCharge);
                    cmd.Parameters.AddWithValue("@FittingCharge", item.FittingCharge);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    if (rows == 0)
                        return NotFound("Record not found for update.");

                    return new JsonResult(new { success = true, message = "Installation charge updated successfully!" });
                }

                // INSERT MODE
                int nextSl;
                const string nextSlSql = "SELECT ISNULL(MAX(SL), 0) + 1 FROM [dbo].[JobCardInstallationCharge]";
                await using (var slCmd = new SqlCommand(nextSlSql, conn))
                {
                    nextSl = Convert.ToInt32(await slCmd.ExecuteScalarAsync());
                }

                const string insertSql = @"
                    INSERT INTO [dbo].[JobCardInstallationCharge]
                        (SL, Product, Brand, CapacityRange, InstallationCharge, OpeningCharge, FittingCharge)
                    VALUES
                        (@SL, @Product, @Brand, @CapacityRange, @InstallationCharge, @OpeningCharge, @FittingCharge)";

                await using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@SL", nextSl);
                    cmd.Parameters.AddWithValue("@Product", product);
                    cmd.Parameters.AddWithValue("@Brand", brand);
                    cmd.Parameters.AddWithValue("@CapacityRange", capacityRange);
                    cmd.Parameters.AddWithValue("@InstallationCharge", item.InstallationCharge);
                    cmd.Parameters.AddWithValue("@OpeningCharge", item.OpeningCharge);
                    cmd.Parameters.AddWithValue("@FittingCharge", item.FittingCharge);
                    await cmd.ExecuteNonQueryAsync();
                }

                return new JsonResult(new { success = true, message = "Installation charge saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Database error: " + ex.Message);
            }
        }

        // DELETE: ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] InstallationChargeDto? model)
        {
            if (model?.SL == null || model.SL <= 0)
                return BadRequest("Invalid SL.");

            try
            {
                await using var conn = new SqlConnection(GetConnectionString());
                const string deleteSql = "DELETE FROM [dbo].[JobCardInstallationCharge] WHERE SL = @SL";

                await using var cmd = new SqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@SL", model.SL.Value);

                await conn.OpenAsync();
                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)
                    return NotFound("Record not found.");

                return new JsonResult(new { success = true, message = "Deleted successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error deleting record: " + ex.Message);
            }
        }

        public class InstallationChargeDto
        {
            public int? SL { get; set; }
            public string? Product { get; set; }
            public string? Brand { get; set; }
            public string? CapacityRange { get; set; }
            public double InstallationCharge { get; set; }
            public double OpeningCharge { get; set; }
            public double FittingCharge { get; set; }
        }
    }
}