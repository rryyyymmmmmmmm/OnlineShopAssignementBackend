using Dapper;
using MySqlConnector;
using OnlineShopAssignement.Data;
using OnlineShopAssignement.Models;

namespace OnlineShopAssignement.Repositories;

public class OrderRepository(DbConnectionFactory db)
{
    /// <summary>
    /// Places an order inside a serialisable transaction.
    /// Uses SELECT … FOR UPDATE to lock each product row, preventing
    /// concurrent requests from overselling stock.
    /// Returns the new order on success, or null when the idempotency key already exists.
    /// Throws <see cref="InvalidOperationException"/> when any item is out of stock.
    /// </summary>
    public async Task<Order?> CreateOrderAsync(
        int customerId,
        string idempotencyKey,
        List<CartItem> cartItems)
    {
        await using var conn = db.CreateConnection();
        await conn.OpenAsync();

        // Start a serialisable transaction so FOR UPDATE locks are honoured
        await using var tx = await conn.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            // 1. Idempotency check — return existing order if key already used
            var existing = await conn.QuerySingleOrDefaultAsync<Order>(
                "SELECT * FROM Orders WHERE IdempotencyKey = @Key",
                new { Key = idempotencyKey },
                transaction: tx);

            if (existing is not null)
                return null; // signal duplicate to the service layer

            // 2. Lock product rows and verify stock
            decimal total = 0;
            var snapshots = new List<(CartItem item, decimal price)>();

            foreach (var item in cartItems)
            {
                var product = await conn.QuerySingleOrDefaultAsync<Product>(
                    "SELECT * FROM Products WHERE Id = @Id FOR UPDATE",
                    new { item.ProductId },
                    transaction: tx)
                    ?? throw new InvalidOperationException($"Product {item.ProductId} not found.");

                if (product.StockQuantity < item.Quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock for '{product.Name}': " +
                        $"requested {item.Quantity}, available {product.StockQuantity}.");

                snapshots.Add((item, product.Price));
                total += product.Price * item.Quantity;
            }

            // 3. Decrement stock
            foreach (var (item, _) in snapshots)
            {
                await conn.ExecuteAsync(
                    "UPDATE Products SET StockQuantity = StockQuantity - @Qty WHERE Id = @Id",
                    new { Qty = item.Quantity, Id = item.ProductId },
                    transaction: tx);
            }

            // 4. Create the Order record
            var orderId = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO Orders (CustomerId, IdempotencyKey, Status, TotalPrice, CreatedAt)
                  VALUES (@CustomerId, @Key, 'Confirmed', @Total, UTC_TIMESTAMP());
                  SELECT LAST_INSERT_ID();",
                new { CustomerId = customerId, Key = idempotencyKey, Total = total },
                transaction: tx);

            // 5. Create OrderItems
            foreach (var (item, price) in snapshots)
            {
                await conn.ExecuteAsync(
                    @"INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                      VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)",
                    new { OrderId = orderId, item.ProductId, item.Quantity, UnitPrice = price },
                    transaction: tx);
            }

            await tx.CommitAsync();

            return await GetByIdAsync(orderId);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<IEnumerable<Order>> GetAllAsync()
    {
        using var conn = db.CreateConnection();
        var orders = (await conn.QueryAsync<Order>("SELECT * FROM Orders ORDER BY CreatedAt DESC")).ToList();
        await HydrateItemsAsync(conn, orders);
        return orders;
    }

    public async Task<IEnumerable<Order>> GetByCustomerAsync(int customerId)
    {
        using var conn = db.CreateConnection();
        var orders = (await conn.QueryAsync<Order>(
            "SELECT * FROM Orders WHERE CustomerId = @CustomerId ORDER BY CreatedAt DESC",
            new { CustomerId = customerId })).ToList();
        await HydrateItemsAsync(conn, orders);
        return orders;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        using var conn = db.CreateConnection();
        var order = await conn.QuerySingleOrDefaultAsync<Order>(
            "SELECT * FROM Orders WHERE Id = @Id",
            new { Id = id });

        if (order is null) return null;

        order.Items = (await conn.QueryAsync<OrderItem>(
            @"SELECT oi.*, p.Name AS ProductName
              FROM OrderItems oi
              JOIN Products p ON p.Id = oi.ProductId
              WHERE oi.OrderId = @OrderId",
            new { OrderId = id })).ToList();

        return order;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static async Task HydrateItemsAsync(MySqlConnection conn, List<Order> orders)
    {
        if (orders.Count == 0) return;

        var orderIds = orders.Select(o => o.Id).ToArray();
        var items = (await conn.QueryAsync<OrderItem>(
            @"SELECT oi.*, p.Name AS ProductName
              FROM OrderItems oi
              JOIN Products p ON p.Id = oi.ProductId
              WHERE oi.OrderId IN @Ids",
            new { Ids = orderIds })).ToList();

        var lookup = items.ToLookup(i => i.OrderId);
        foreach (var order in orders)
            order.Items = lookup[order.Id].ToList();
    }
}
