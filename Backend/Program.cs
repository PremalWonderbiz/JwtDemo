using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = "your-super-secret-key-min-32-chars-long!!";
var jwtIssuer = "https://localhost:5001";
var jwtAudience = "https://localhost:3000";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies["access_token"];
                return Task.CompletedTask;
            }
        };
    });

// Add Authorization with Role-based policies
builder.Services.AddAuthorization(options =>
{
    // Policy: Require "Admin" OR "SuperAdmin" role
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin", "SuperAdmin"));

    // Policy: Require "SuperAdmin" role only
    options.AddPolicy("SuperAdminOnly", policy =>
        policy.RequireRole("SuperAdmin"));

    // Policy: Custom requirement (at least one role)
    options.AddPolicy("HasAnyRole", policy =>
        policy.RequireAssertion(context =>
            context.User.HasClaim(c => c.Type == ClaimTypes.Role)));
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://localhost:3000")
              .AllowCredentials()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// In-memory user database with roles
var users = new Dictionary<string, (string Password, string Role)>
{
    { "user", ("password", "User") },
    { "admin", ("password", "Admin") },
    { "superadmin", ("password", "SuperAdmin") }
};

// POST /auth/login - Now includes role in JWT
app.MapPost("/auth/login", (LoginRequest req, HttpContext ctx) =>
{
    if (!users.TryGetValue(req.Username, out var userInfo))
    {
        return Results.Unauthorized();
    }

    if (userInfo.Password != req.Password)
    {
        return Results.Unauthorized();
    }

    // Create JWT with role claim
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.UTF8.GetBytes(jwtKey);
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, req.Username),
            new Claim(ClaimTypes.Role, userInfo.Role),  // ← Role added here!
            new Claim("sub", req.Username)
        }),
        Expires = DateTime.UtcNow.AddHours(1),
        Issuer = jwtIssuer,
        Audience = jwtAudience,
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(key),
            SecurityAlgorithms.HmacSha256Signature)
    };

    var token = tokenHandler.CreateToken(tokenDescriptor);
    var tokenString = tokenHandler.WriteToken(token);

    ctx.Response.Cookies.Append("access_token", tokenString, new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        MaxAge = TimeSpan.FromHours(1)
    });

    return Results.Ok(new
    {
        message = "Login successful",
        username = req.Username,
        role = userInfo.Role
    });
});

// GET /auth/me - Returns username and role
app.MapGet("/auth/me", (HttpContext ctx) =>
{
    var username = ctx.User.Identity?.Name;
    var role = ctx.User.FindFirst(ClaimTypes.Role)?.Value;

    if (string.IsNullOrEmpty(username))
    {
        return Results.Unauthorized();
    }

    // Debug: Show all claims
    Console.WriteLine("=== User Claims ===");
    foreach (var claim in ctx.User.Claims)
    {
        Console.WriteLine($"{claim.Type}: {claim.Value}");
    }

    return Results.Ok(new { username, role });
}).RequireAuthorization();

// POST /auth/logout
app.MapPost("/auth/logout", (HttpContext ctx) =>
{
    ctx.Response.Cookies.Delete("access_token", new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None
    });

    return Results.Ok(new { message = "Logged out" });
});

// ============================================================
// RBAC DEMO ENDPOINTS
// ============================================================

// Public dashboard - Any authenticated user
app.MapGet("/api/dashboard", (HttpContext ctx) =>
{
    var username = ctx.User.Identity?.Name;
    var role = ctx.User.FindFirst(ClaimTypes.Role)?.Value;

    return Results.Ok(new
    {
        message = $"Welcome to dashboard, {username}!",
        role,
        accessLevel = "basic"
    });
}).RequireAuthorization();

// View all users - Admin or SuperAdmin only
app.MapGet("/api/users", (HttpContext ctx) =>
{
    var role = ctx.User.FindFirst(ClaimTypes.Role)?.Value;

    var userList = users.Select(u => new {
        username = u.Key,
        role = u.Value.Role
    });

    return Results.Ok(new
    {
        message = $"User list accessed by {role}",
        users = userList
    });
}).RequireAuthorization("AdminOnly"); // ← Policy: Admin OR SuperAdmin

// Analytics - Admin or SuperAdmin only
app.MapGet("/api/analytics", (HttpContext ctx) =>
{
    var username = ctx.User.Identity?.Name;
    var role = ctx.User.FindFirst(ClaimTypes.Role)?.Value;

    return Results.Ok(new
    {
        message = "Analytics dashboard",
        data = new
        {
            totalUsers = users.Count,
            activeAdmins = users.Count(u => u.Value.Role == "Admin"),
            accessedBy = username,
            accessedByRole = role
        }
    });
}).RequireAuthorization("AdminOnly");

// Create user - SuperAdmin only
app.MapPost("/api/users/create", (CreateUserRequest req, HttpContext ctx) =>
{
    var adminUsername = ctx.User.Identity?.Name;

    if (users.ContainsKey(req.Username))
    {
        return Results.BadRequest(new { error = "User already exists" });
    }

    users[req.Username] = (req.Password, req.Role);

    return Results.Ok(new
    {
        message = $"User '{req.Username}' created by SuperAdmin '{adminUsername}'",
        newUser = new { username = req.Username, role = req.Role }
    });
}).RequireAuthorization("SuperAdminOnly"); // ← Policy: SuperAdmin ONLY

// Delete user - SuperAdmin only
app.MapDelete("/api/users/{username}", (string username, HttpContext ctx) =>
{
    var adminUsername = ctx.User.Identity?.Name;

    if (username == adminUsername)
    {
        return Results.BadRequest(new { error = "Cannot delete yourself!" });
    }

    if (!users.ContainsKey(username))
    {
        return Results.NotFound(new { error = "User not found" });
    }

    users.Remove(username);

    return Results.Ok(new
    {
        message = $"User '{username}' deleted by SuperAdmin '{adminUsername}'"
    });
}).RequireAuthorization("SuperAdminOnly");

// Manual role check example (without policy)
app.MapGet("/api/settings", (HttpContext ctx) =>
{
    var role = ctx.User.FindFirst(ClaimTypes.Role)?.Value;

    // Manual role checking
    if (role != "Admin" && role != "SuperAdmin")
    {
        return Results.Forbid(); // 403 Forbidden
    }

    return Results.Ok(new
    {
        message = "Settings page",
        settings = new { theme = "dark", notifications = true }
    });
}).RequireAuthorization(); // ← Just authenticated, manual check inside

app.Run("https://localhost:5001");

record LoginRequest(string Username, string Password);
record CreateUserRequest(string Username, string Password, string Role);