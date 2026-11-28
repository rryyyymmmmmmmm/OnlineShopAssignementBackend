using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineShopAssignement.DTOs.Products;
using OnlineShopAssignement.Models;
using OnlineShopAssignement.Repositories;

namespace OnlineShopAssignement.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController(
    ProductRepository products,
    IWebHostEnvironment env) : ControllerBase
{
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5 MB

    // ── Public (any authenticated user) ─────────────────────────────────────

    /// <summary>List all products with their current stock.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await products.GetAllAsync());

    /// <summary>Get a single product by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await products.GetByIdAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    // ── Admin-only ───────────────────────────────────────────────────────────

    /// <summary>
    /// Create a new product. Send as multipart/form-data.
    /// Fields: Name, Description, Price, StockQuantity, Image (optional file).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromForm] CreateProductRequest request,
        IFormFile? image)
    {
        if (request.Price <= 0)
            return BadRequest(new { message = "Price must be greater than 0." });
        if (request.StockQuantity < 0)
            return BadRequest(new { message = "Stock quantity cannot be negative." });

        string? imageUrl = null;
        if (image is not null)
        {
            var validationError = ValidateImage(image);
            if (validationError is not null)
                return BadRequest(new { message = validationError });

            imageUrl = await SaveImageAsync(image);
        }

        var product = new Product
        {
            Name          = request.Name,
            Description   = request.Description,
            Price         = request.Price,
            StockQuantity = request.StockQuantity,
            ImageUrl      = imageUrl
        };

        var id = await products.CreateAsync(product);
        product.Id = id;

        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    /// <summary>
    /// Upload or replace a product's image. Send as multipart/form-data with an 'image' file field.
    /// </summary>
    [HttpPut("{id:int}/image")]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadImage(int id, IFormFile image)
    {
        var product = await products.GetByIdAsync(id);
        if (product is null) return NotFound();

        var validationError = ValidateImage(image);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        // Delete old image file if present
        DeleteImageFile(product.ImageUrl);

        product.ImageUrl = await SaveImageAsync(image);
        await products.UpdateAsync(product);

        return Ok(new { product.Id, product.ImageUrl });
    }

    /// <summary>Delete a product by ID. Also removes its image file.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        // Returns null if product not found, empty string if found but no image
        var imageUrl = await products.DeleteAsync(id);
        if (imageUrl is null)
            return NotFound();

        // Clean up the image file from disk
        DeleteImageFile(imageUrl);

        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private string? ValidateImage(IFormFile file)
    {
        if (file.Length == 0)
            return "Image file is empty.";
        if (file.Length > MaxImageSizeBytes)
            return $"Image exceeds the maximum allowed size of {MaxImageSizeBytes / 1024 / 1024} MB.";

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext))
            return $"Unsupported image format '{ext}'. Allowed: {string.Join(", ", AllowedImageExtensions)}";

        return null;
    }

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        var uploadsDir = Path.Combine(env.WebRootPath, "images", "products");
        Directory.CreateDirectory(uploadsDir);

        var ext      = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }

    private void DeleteImageFile(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return;

        // imageUrl is like "/images/products/abc.jpg"
        var relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var filePath = Path.Combine(env.WebRootPath, relativePath);

        if (System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);
    }
}
