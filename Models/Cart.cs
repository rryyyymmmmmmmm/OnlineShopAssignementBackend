namespace OnlineShopAssignement.Models;

public class Cart
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation (not persisted as a column)
    public List<CartItem> Items { get; set; } = [];
}
