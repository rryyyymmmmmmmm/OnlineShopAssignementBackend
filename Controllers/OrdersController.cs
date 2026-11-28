using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineShopAssignement.DTOs.Order;
using OnlineShopAssignement.Services;

namespace OnlineShopAssignement.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    private int CustomerId =>
        int.Parse(User.FindFirstValue("sub")!);

    /// <summary>
    /// Confirm the current cart as an order.
    /// Requires the 'Idempotency-Key' header (a UUID) to prevent duplicate submissions.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PlaceOrder(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "The 'Idempotency-Key' header is required." });

        try
        {
            var (order, isDuplicate) = await orderService.PlaceOrderAsync(CustomerId, idempotencyKey);

            if (isDuplicate)
                return Conflict(new { message = "This order was already submitted (duplicate Idempotency-Key)." });

            return CreatedAtAction(nameof(GetById), new { id = order!.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>List all orders placed by any customer (+ full item details).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await orderService.GetAllOrdersAsync());

    /// <summary>List only the authenticated customer's own orders.</summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMy()
        => Ok(await orderService.GetMyOrdersAsync(CustomerId));

    /// <summary>Get full detail of a single order by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await orderService.GetOrderByIdAsync(id);
        return order is null ? NotFound() : Ok(order);
    }
}
