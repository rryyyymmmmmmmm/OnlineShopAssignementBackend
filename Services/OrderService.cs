using OnlineShopAssignement.DTOs.Order;
using OnlineShopAssignement.Models;
using OnlineShopAssignement.Repositories;

namespace OnlineShopAssignement.Services;

public interface IOrderService
{
    /// <summary>
    /// Confirms the customer's cart as an order.
    /// Returns (order, isDuplicate) — isDuplicate = true when the idempotency key was already used.
    /// </summary>
    Task<(OrderDto? order, bool isDuplicate)> PlaceOrderAsync(int customerId, string idempotencyKey);

    Task<IEnumerable<OrderDto>> GetAllOrdersAsync();
    Task<IEnumerable<OrderDto>> GetMyOrdersAsync(int customerId);
    Task<OrderDto?> GetOrderByIdAsync(int orderId);
}

public class OrderService(
    OrderRepository orders,
    CartRepository carts) : IOrderService
{
    public async Task<(OrderDto? order, bool isDuplicate)> PlaceOrderAsync(
        int customerId, string idempotencyKey)
    {
        var cart = await carts.GetByCustomerIdAsync(customerId);

        if (cart is null || cart.Items.Count == 0)
            throw new InvalidOperationException("Cart is empty.");

        var order = await orders.CreateOrderAsync(customerId, idempotencyKey, cart.Items);

        if (order is null)
            return (null, true); // duplicate key

        // Clear the cart after a successful order
        await carts.DeleteCartAsync(cart.Id);

        return (MapToDto(order), false);
    }

    public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
        => (await orders.GetAllAsync()).Select(MapToDto);

    public async Task<IEnumerable<OrderDto>> GetMyOrdersAsync(int customerId)
        => (await orders.GetByCustomerAsync(customerId)).Select(MapToDto);

    public async Task<OrderDto?> GetOrderByIdAsync(int orderId)
    {
        var order = await orders.GetByIdAsync(orderId);
        return order is null ? null : MapToDto(order);
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static OrderDto MapToDto(Order o) => new(
        o.Id,
        o.Status.ToString(),
        o.TotalPrice,
        o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(
            i.ProductId,
            i.ProductName ?? string.Empty,
            i.Quantity,
            i.UnitPrice,
            i.UnitPrice * i.Quantity
        )).ToList());
}
