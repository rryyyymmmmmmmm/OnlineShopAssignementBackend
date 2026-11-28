using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OnlineShopAssignement.DTOs.Auth;
using OnlineShopAssignement.Models;
using OnlineShopAssignement.Repositories;

namespace OnlineShopAssignement.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
    Task<bool> RegisterAsync(RegisterRequest request);
}

public class AuthService(
    CustomerRepository customers,
    IConfiguration config) : IAuthService
{
    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        if (await customers.ExistsAsync(request.Username))
            return false;

        var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        await customers.CreateAsync(request.Username, hash, UserRole.Customer);
        return true;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var customer = await customers.FindByUsernameAsync(request.Username);
        if (customer is null) return null;
        if (!BCrypt.Net.BCrypt.Verify(request.Password, customer.PasswordHash)) return null;

        var token = GenerateJwt(customer.Id, customer.Username, customer.Role);
        return new LoginResponse(token, customer.Username, customer.Role.ToString());
    }

    private string GenerateJwt(int id, string username, UserRole role)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("sub",      id.ToString()),
            new Claim("username", username),
            new Claim("role",     role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
