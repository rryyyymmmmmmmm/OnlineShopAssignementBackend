using Microsoft.AspNetCore.Mvc;
using OnlineShopAssignement.DTOs.Auth;
using OnlineShopAssignement.Services;

namespace OnlineShopAssignement.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Register a new customer account.</summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var success = await authService.RegisterAsync(request);
        if (!success)
            return Conflict(new { message = $"Username '{request.Username}' is already taken." });

        return StatusCode(StatusCodes.Status201Created,
            new { message = "Account created successfully." });
    }

    /// <summary>Authenticate and receive a JWT token.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null)
            return Unauthorized(new { message = "Invalid username or password." });

        return Ok(result);
    }
}
