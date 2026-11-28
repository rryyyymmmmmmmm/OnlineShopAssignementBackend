using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineShopAssignement.Repositories;

namespace OnlineShopAssignement.Controllers;

[ApiController]
[Route("api/stock")]
[Authorize]
public class StockController(ProductRepository products) : ControllerBase
{
    /// <summary>List all products with their remaining stock quantity.</summary>
    [HttpGet]
    public async Task<IActionResult> GetStock()
    {
        var all = await products.GetAllAsync();
        var report = all.Select(p => new
        {
            p.Id,
            p.Name,
            p.Price,
            p.StockQuantity
        });
        return Ok(report);
    }
}
