using Dapper;
using OnlineShopAssignement.Data;
using OnlineShopAssignement.Models;

namespace OnlineShopAssignement.Repositories;

public class ProductRepository(DbConnectionFactory db)
{
    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<Product>("SELECT * FROM Products");
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        using var conn = db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Product>(
            "SELECT * FROM Products WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<int> CreateAsync(Product product)
    {
        using var conn = db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO Products (Name, Description, Price, StockQuantity, ImageUrl)
              VALUES (@Name, @Description, @Price, @StockQuantity, @ImageUrl);
              SELECT LAST_INSERT_ID();",
            new
            {
                product.Name,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.ImageUrl
            });
    }

    /// <summary>
    /// Deletes a product and returns its ImageUrl so the caller can clean up the file.
    /// Returns null if the product does not exist.
    /// </summary>
    public async Task<string?> DeleteAsync(int id)
    {
        using var conn = db.CreateConnection();

        var imageUrl = await conn.ExecuteScalarAsync<string?>(
            "SELECT ImageUrl FROM Products WHERE Id = @Id",
            new { Id = id });

        if (imageUrl == null)
        {
            // Check existence separately (product might exist with no image)
            var exists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Products WHERE Id = @Id",
                new { Id = id });

            if (exists == 0) return null; // not found — signal to caller
        }

        await conn.ExecuteAsync("DELETE FROM Products WHERE Id = @Id", new { Id = id });
        return imageUrl ?? string.Empty; // empty string = existed but had no image
    }

    public async Task UpdateAsync(Product product)
    {
        using var conn = db.CreateConnection();
        await conn.ExecuteAsync(
            @"UPDATE Products
              SET Name = @Name, Description = @Description,
                  Price = @Price, StockQuantity = @StockQuantity, ImageUrl = @ImageUrl
              WHERE Id = @Id",
            new
            {
                product.Name,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.ImageUrl,
                product.Id
            });
    }
}
