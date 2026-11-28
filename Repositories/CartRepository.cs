using Dapper;
using OnlineShopAssignement.Data;
using OnlineShopAssignement.Models;

namespace OnlineShopAssignement.Repositories;

public class CartRepository(DbConnectionFactory db)
{
    // ── Cart ────────────────────────────────────────────────────────────────

    public async Task<Cart?> GetByCustomerIdAsync(int customerId)
    {
        using var conn = db.CreateConnection();

        var cart = await conn.QuerySingleOrDefaultAsync<Cart>(
            "SELECT * FROM Carts WHERE CustomerId = @CustomerId",
            new { CustomerId = customerId });

        if (cart is null) return null;

        cart.Items = (await conn.QueryAsync<CartItem>(
            @"SELECT ci.*, p.Name AS ProductName, p.Price AS ProductPrice
              FROM CartItems ci
              JOIN Products p ON p.Id = ci.ProductId
              WHERE ci.CartId = @CartId",
            new { CartId = cart.Id })).ToList();

        return cart;
    }

    public async Task<int> CreateCartAsync(int customerId)
    {
        using var conn = db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO Carts (CustomerId, CreatedAt)
              VALUES (@CustomerId, UTC_TIMESTAMP());
              SELECT LAST_INSERT_ID();",
            new { CustomerId = customerId });
    }

    public async Task DeleteCartAsync(int cartId)
    {
        using var conn = db.CreateConnection();
        // CartItems cascade-delete with the cart
        await conn.ExecuteAsync("DELETE FROM Carts WHERE Id = @CartId", new { CartId = cartId });
    }

    // ── Cart Items ───────────────────────────────────────────────────────────

    public async Task<CartItem?> GetItemAsync(int cartItemId)
    {
        using var conn = db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<CartItem>(
            "SELECT * FROM CartItems WHERE Id = @Id",
            new { Id = cartItemId });
    }

    public async Task<CartItem?> GetItemByProductAsync(int cartId, int productId)
    {
        using var conn = db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<CartItem>(
            "SELECT * FROM CartItems WHERE CartId = @CartId AND ProductId = @ProductId",
            new { CartId = cartId, ProductId = productId });
    }

    public async Task AddItemAsync(int cartId, int productId, int quantity)
    {
        using var conn = db.CreateConnection();
        // If the product is already in the cart, increment quantity
        await conn.ExecuteAsync(
            @"INSERT INTO CartItems (CartId, ProductId, Quantity)
              VALUES (@CartId, @ProductId, @Quantity)
              ON DUPLICATE KEY UPDATE Quantity = Quantity + @Quantity",
            new { CartId = cartId, ProductId = productId, Quantity = quantity });
    }

    public async Task UpdateItemAsync(int cartItemId, int quantity)
    {
        using var conn = db.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE CartItems SET Quantity = @Quantity WHERE Id = @Id",
            new { Quantity = quantity, Id = cartItemId });
    }

    public async Task DeleteItemAsync(int cartItemId)
    {
        using var conn = db.CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM CartItems WHERE Id = @Id",
            new { Id = cartItemId });
    }
}
