using MySqlConnector;

namespace OnlineShopAssignement.Data;

/// <summary>
/// Creates and opens a fresh MySqlConnection from the configured connection string.
/// Register as Transient so each repository call gets its own connection.
/// </summary>
public class DbConnectionFactory(string connectionString)
{
    public MySqlConnection CreateConnection() => new(connectionString);
}
