namespace OnlineShopAssignement.Models;

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }

    // Joined from Products (not a column in CartItems)
    public string? ProductName { get; set; }
    public decimal? ProductPrice { get; set; }
}
