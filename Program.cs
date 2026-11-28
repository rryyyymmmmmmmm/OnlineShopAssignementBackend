using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OnlineShopAssignement.Data;
using OnlineShopAssignement.Middleware;
using OnlineShopAssignement.Models;
using OnlineShopAssignement.Repositories;
using OnlineShopAssignement.Services;

var builder = WebApplication.CreateBuilder(args);

// ── External local configuration (gitignored) ─────────────────────────────────
// appsettings.Local.json overrides appsettings.json and is never committed.
// Copy appsettings.Local.json.example → appsettings.Local.json and fill in your credentials.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// ── Database ─────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("MariaDb")
    ?? throw new InvalidOperationException("Missing 'ConnectionStrings:MariaDb' in configuration.");

builder.Services.AddSingleton(new DbConnectionFactory(connectionString));

// ── Repositories ──────────────────────────────────────────────────────────────
builder.Services.AddScoped<CustomerRepository>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<CartRepository>();
builder.Services.AddScoped<OrderRepository>();

// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();

// ── JWT Authentication ────────────────────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtSecret  = jwtSection["Secret"]
    ?? throw new InvalidOperationException("Missing 'Jwt:Secret' in configuration.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // Disable automatic claim-name remapping so "sub" and "role" arrive as-is
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtSection["Issuer"],
            ValidAudience            = jwtSection["Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSecret)),
            // Tell ASP.NET Core which claim carries the user's role
            RoleClaimType = "role",
            NameClaimType = "sub"
        };
    });

builder.Services.AddAuthorization();

// ── Controllers ───────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── Static files (product images served from wwwroot/) ───────────────────────
// Ensure wwwroot exists so StaticFiles middleware doesn't throw on startup
var wwwroot = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(Path.Combine(wwwroot, "images", "products"));

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "Online Shop API",
        Version     = "v1",
        Description = "Backend for the Online Shop assignment"
    });

    // Allow pasting a JWT token in the Swagger UI
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT token (without the 'Bearer ' prefix)."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── Build ─────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Seed admin account ────────────────────────────────────────────────────────
await SeedAdminAsync(app);

// ── Middleware pipeline ───────────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Online Shop API v1"));
}

app.UseStaticFiles(); // serves /wwwroot (product images at /images/products/*)

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ── Admin seed helper ─────────────────────────────────────────────────────────
static async Task SeedAdminAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var customerRepo = scope.ServiceProvider.GetRequiredService<CustomerRepository>();

    try
    {
        if (!await customerRepo.ExistsAsync("admin"))
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("admin");
            await customerRepo.CreateAsync("admin", hash, UserRole.Admin);
            app.Logger.LogInformation("Admin account created.");
        }
    }
    catch (Exception ex)
    {
        // DB might not be reachable yet — log and continue; app still starts
        app.Logger.LogWarning(ex, "Could not seed admin account. Ensure the database is running.");
    }
}
