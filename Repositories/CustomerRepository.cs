using Dapper;
using OnlineShopAssignement.Data;
using OnlineShopAssignement.Models;

namespace OnlineShopAssignement.Repositories;

public class CustomerRepository(DbConnectionFactory db)
{
    public async Task<Customer?> FindByUsernameAsync(string username)
    {
        using var conn = db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Customer>(
            "SELECT * FROM Customers WHERE Username = @Username",
            new { Username = username });
    }

    public async Task<Customer?> FindByIdAsync(int id)
    {
        using var conn = db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Customer>(
            "SELECT * FROM Customers WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<int> CreateAsync(string username, string passwordHash, UserRole role = UserRole.Customer)
    {
        using var conn = db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO Customers (Username, PasswordHash, Role, CreatedAt)
              VALUES (@Username, @PasswordHash, @Role, UTC_TIMESTAMP());
              SELECT LAST_INSERT_ID();",
            new { Username = username, PasswordHash = passwordHash, Role = role.ToString() });
    }

    public async Task<bool> ExistsAsync(string username)
    {
        using var conn = db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Customers WHERE Username = @Username",
            new { Username = username }) > 0;
    }
}
