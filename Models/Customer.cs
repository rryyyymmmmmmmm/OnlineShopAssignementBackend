namespace OnlineShopAssignement.Models;

public enum UserRole
{
    Customer,
    Admin
}

public class Customer
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public DateTime CreatedAt { get; set; }
}
