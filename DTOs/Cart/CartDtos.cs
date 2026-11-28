namespace OnlineShopAssignement.DTOs.Cart;

public record AddCartItemRequest(int ProductId, int Quantity);
public record UpdateCartItemRequest(int Quantity);

public record CartItemDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal Subtotal);

public record CartDto(
    int Id,
    List<CartItemDto> Items,
    decimal Total);
