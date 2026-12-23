using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace WebSacollex.Pages.Settings
{
    public class ProductInfoModel : PageModel
    {
        private readonly string _connectionString;

        public ProductInfoModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("MyConnectionSting")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        public void OnGet()
        {
        }

        // READ: GET ?handler=LoadData
        public async Task<IActionResult> OnGetLoadDataAsync()
        {
            var rows = new List<ProductInfoDto>();

            const string sql = @"
                SELECT Brand, Product, Model
                FROM JobCardProductInfo
                ORDER BY Brand, Product, Model";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add(new ProductInfoDto
                {
                    Brand = reader["Brand"]?.ToString() ?? string.Empty,
                    Product = reader["Product"]?.ToString() ?? string.Empty,
                    Model = reader["Model"]?.ToString() ?? string.Empty
                });
            }

            return new JsonResult(new { data = rows });
        }

        // CREATE & UPDATE: POST ?handler=SaveData
        public async Task<IActionResult> OnPostSaveDataAsync([FromBody] List<ProductInfoSaveDto>? items)
        {
            if (items is null || items.Count == 0)
            {
                return BadRequest(new { message = "No product info payload received." });
            }

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

            try
            {
                foreach (var item in items)
                {
                    var brand = item.Brand?.Trim() ?? string.Empty;
                    var product = item.Product?.Trim() ?? string.Empty;
                    var model = item.Model?.Trim() ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(brand) ||
                        string.IsNullOrWhiteSpace(product) ||
                        string.IsNullOrWhiteSpace(model))
                    {
                        await tx.RollbackAsync();
                        return BadRequest(new { message = "Brand, Product, and Model are required." });
                    }

                    var hasOriginal =
                        !string.IsNullOrWhiteSpace(item.OriginalBrand) &&
                        !string.IsNullOrWhiteSpace(item.OriginalProduct) &&
                        !string.IsNullOrWhiteSpace(item.OriginalModel);

                    if (hasOriginal)
                    {
                        // Check if target key already exists on another row
                        const string dupSql = @"
                            SELECT COUNT(1)
                            FROM JobCardProductInfo
                            WHERE Brand = @Brand AND Product = @Product AND Model = @Model
                              AND NOT (Brand = @OrigBrand AND Product = @OrigProduct AND Model = @OrigModel)";

                        await using var dupCmd = new SqlCommand(dupSql, conn, tx);
                        dupCmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 150).Value = brand;
                        dupCmd.Parameters.Add("@Product", SqlDbType.NVarChar, 150).Value = product;
                        dupCmd.Parameters.Add("@Model", SqlDbType.NVarChar, 150).Value = model;
                        dupCmd.Parameters.Add("@OrigBrand", SqlDbType.NVarChar, 150).Value = item.OriginalBrand!.Trim();
                        dupCmd.Parameters.Add("@OrigProduct", SqlDbType.NVarChar, 150).Value = item.OriginalProduct!.Trim();
                        dupCmd.Parameters.Add("@OrigModel", SqlDbType.NVarChar, 150).Value = item.OriginalModel!.Trim();

                        var dupCount = Convert.ToInt32(await dupCmd.ExecuteScalarAsync());
                        if (dupCount > 0)
                        {
                            await tx.RollbackAsync();
                            return StatusCode(StatusCodes.Status409Conflict, new { message = "That Brand, Product, and Model combination already exists." });
                        }

                        const string updateSql = @"
                            UPDATE JobCardProductInfo
                            SET Brand = @Brand,
                                Product = @Product,
                                Model = @Model
                            WHERE Brand = @OrigBrand
                              AND Product = @OrigProduct
                              AND Model = @OrigModel";

                        await using var updateCmd = new SqlCommand(updateSql, conn, tx);
                        updateCmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 150).Value = brand;
                        updateCmd.Parameters.Add("@Product", SqlDbType.NVarChar, 150).Value = product;
                        updateCmd.Parameters.Add("@Model", SqlDbType.NVarChar, 150).Value = model;
                        updateCmd.Parameters.Add("@OrigBrand", SqlDbType.NVarChar, 150).Value = item.OriginalBrand!.Trim();
                        updateCmd.Parameters.Add("@OrigProduct", SqlDbType.NVarChar, 150).Value = item.OriginalProduct!.Trim();
                        updateCmd.Parameters.Add("@OrigModel", SqlDbType.NVarChar, 150).Value = item.OriginalModel!.Trim();

                        var affected = await updateCmd.ExecuteNonQueryAsync();
                        if (affected == 0)
                        {
                            await tx.RollbackAsync();
                            return NotFound(new { message = "Original record not found for update." });
                        }
                    }
                    else
                    {
                        // Prevent exact duplicate insert
                        const string existsSql = @"
                            SELECT COUNT(1)
                            FROM JobCardProductInfo
                            WHERE Brand = @Brand AND Product = @Product AND Model = @Model";

                        await using var existsCmd = new SqlCommand(existsSql, conn, tx);
                        existsCmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 150).Value = brand;
                        existsCmd.Parameters.Add("@Product", SqlDbType.NVarChar, 150).Value = product;
                        existsCmd.Parameters.Add("@Model", SqlDbType.NVarChar, 150).Value = model;

                        var existsCount = Convert.ToInt32(await existsCmd.ExecuteScalarAsync());
                        if (existsCount > 0)
                        {
                            await tx.RollbackAsync();
                            return StatusCode(StatusCodes.Status409Conflict, new { message = "This Brand, Product, and Model already exists." });
                        }

                        const string insertSql = @"
                            INSERT INTO JobCardProductInfo (Brand, Product, Model)
                            VALUES (@Brand, @Product, @Model)";

                        await using var insertCmd = new SqlCommand(insertSql, conn, tx);
                        insertCmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 150).Value = brand;
                        insertCmd.Parameters.Add("@Product", SqlDbType.NVarChar, 150).Value = product;
                        insertCmd.Parameters.Add("@Model", SqlDbType.NVarChar, 150).Value = model;

                        await insertCmd.ExecuteNonQueryAsync();
                    }
                }

                await tx.CommitAsync();
                return new JsonResult(new { message = "Product info saved successfully." });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { message = "Failed to save product info.", detail = ex.Message });
            }
        }

        // DELETE: POST ?handler=DeleteData
        public async Task<IActionResult> OnPostDeleteDataAsync([FromBody] ProductInfoDto? item)
        {
            if (item is null ||
                string.IsNullOrWhiteSpace(item.Brand) ||
                string.IsNullOrWhiteSpace(item.Product) ||
                string.IsNullOrWhiteSpace(item.Model))
            {
                return BadRequest(new { message = "Brand, Product, and Model are required to delete." });
            }

            const string sql = @"
                DELETE FROM JobCardProductInfo
                WHERE Brand = @Brand
                  AND Product = @Product
                  AND Model = @Model";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add("@Brand", SqlDbType.NVarChar, 150).Value = item.Brand.Trim();
            cmd.Parameters.Add("@Product", SqlDbType.NVarChar, 150).Value = item.Product.Trim();
            cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 150).Value = item.Model.Trim();

            await conn.OpenAsync();
            var affected = await cmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                return NotFound(new { message = "Record not found." });
            }

            return new JsonResult(new { message = "Product info deleted successfully." });
        }

        public sealed class ProductInfoDto
        {
            public string Brand { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
        }

        public sealed class ProductInfoSaveDto
        {
            public string? OriginalBrand { get; set; }
            public string? OriginalProduct { get; set; }
            public string? OriginalModel { get; set; }
            public string Brand { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
        }
    }
}