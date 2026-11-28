using OnlineShopAssignement.DTOs.Cart;
using OnlineShopAssignement.Models;
using OnlineShopAssignement.Repositories;

namespace OnlineShopAssignement.Services;

public interface ICartService
{
    Task<CartDto?> GetCartAsync(int customerId);
    Task<CartDto> AddItemAsync(int customerId, AddCartItemRequest request);
    Task<CartDto?> UpdateItemAsync(int customerId, int cartItemId, UpdateCartItemRequest request);
    Task<bool> DeleteItemAsync(int customerId, int cartItemId);
    Task<bool> ClearCartAsync(int customerId);
}

public class CartService(
    CartRepository carts,
    ProductRepository products) : ICartService
{
    public async Task<CartDto?> GetCartAsync(int customerId)
    {
        var cart = await carts.GetByCustomerIdAsync(customerId);
        return cart is null ? null : MapToDto(cart);
    }

    public async Task<CartDto> AddItemAsync(int customerId, AddCartItemRequest request)
    {
        if (request.Quantity < 1)
            throw new ArgumentException("Quantity must be at least 1.");

        var product = await products.GetByIdAsync(request.ProductId)
            ?? throw new KeyNotFoundException($"Product {request.ProductId} not found.");

        // Get or create cart
        var cart = await carts.GetByCustomerIdAsync(customerId);
        int cartId;
        if (cart is null)
            cartId = await carts.CreateCartAsync(customerId);
        else
            cartId = cart.Id;

        await carts.AddItemAsync(cartId, request.ProductId, request.Quantity);

        var updated = await carts.GetByCustomerIdAsync(customerId);
        return MapToDto(updated!);
    }

    public async Task<CartDto?> UpdateItemAsync(int customerId, int cartItemId, UpdateCartItemRequest request)
    {
        if (request.Quantity < 1)
            throw new ArgumentException("Quantity must be at least 1.");

        var item = await carts.GetItemAsync(cartItemId);
        if (item is null) return null;

        // Verify the item belongs to this customer's cart
        var cart = await carts.GetByCustomerIdAsync(customerId);
        if (cart is null || cart.Id != item.CartId) return null;

        await carts.UpdateItemAsync(cartItemId, request.Quantity);
        var updated = await carts.GetByCustomerIdAsync(customerId);
        return MapToDto(updated!);
    }

    public async Task<bool> DeleteItemAsync(int customerId, int cartItemId)
    {
        var item = await carts.GetItemAsync(cartItemId);
        if (item is null) return false;

        var cart = await carts.GetByCustomerIdAsync(customerId);
        if (cart is null || cart.Id != item.CartId) return false;

        await carts.DeleteItemAsync(cartItemId);
        return true;
    }

    public async Task<bool> ClearCartAsync(int customerId)
    {
        var cart = await carts.GetByCustomerIdAsync(customerId);
        if (cart is null) return false;

        await carts.DeleteCartAsync(cart.Id);
        return true;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static CartDto MapToDto(Cart cart)
    {
        var items = cart.Items.Select(i => new CartItemDto(
            i.Id,
            i.ProductId,
            i.ProductName ?? string.Empty,
            i.ProductPrice ?? 0,
            i.Quantity,
            (i.ProductPrice ?? 0) * i.Quantity
        )).ToList();

        return new CartDto(cart.Id, items, items.Sum(i => i.Subtotal));
    }
}
