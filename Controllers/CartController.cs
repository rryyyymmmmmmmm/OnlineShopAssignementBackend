using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineShopAssignement.DTOs.Cart;
using OnlineShopAssignement.Services;

namespace OnlineShopAssignement.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController(ICartService cartService) : ControllerBase
{
    private int CustomerId =>
        int.Parse(User.FindFirstValue("sub")!);

    /// <summary>View the current customer's cart.</summary>
    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var cart = await cartService.GetCartAsync(CustomerId);
        return cart is null
            ? Ok(new { message = "Cart is empty.", items = Array.Empty<object>() })
            : Ok(cart);
    }

    /// <summary>Add a product to the cart (or increase its quantity if already present).</summary>
    [HttpPost("items")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddItem([FromBody] AddCartItemRequest request)
    {
        try
        {
            var cart = await cartService.AddItemAsync(CustomerId, request);
            return Ok(cart);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Update the quantity of a specific cart item.</summary>
    [HttpPut("items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItem(int itemId, [FromBody] UpdateCartItemRequest request)
    {
        try
        {
            var cart = await cartService.UpdateItemAsync(CustomerId, itemId, request);
            return cart is null ? NotFound() : Ok(cart);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Remove a specific item from the cart.</summary>
    [HttpDelete("items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(int itemId)
    {
        var success = await cartService.DeleteItemAsync(CustomerId, itemId);
        return success ? NoContent() : NotFound();
    }

    /// <summary>Clear all items from the cart.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ClearCart()
    {
        var success = await cartService.ClearCartAsync(CustomerId);
        return success ? NoContent() : NotFound();
    }
}
