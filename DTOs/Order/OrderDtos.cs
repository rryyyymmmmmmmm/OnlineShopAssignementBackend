namespace OnlineShopAssignement.DTOs.Order;

public record OrderItemDto(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);

public record OrderDto(
    int Id,
    string Status,
    decimal TotalPrice,
    DateTime CreatedAt,
    List<OrderItemDto> Items);
