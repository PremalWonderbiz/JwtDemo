using Azure.Core;
using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RefreshTokenJwtDemo.Interfaces;
using RefreshTokenJwtDemo.Models;
using RefreshTokenJwtDemo.Services;
using System.Security.Claims;

namespace RefreshTokenJwtDemo.Controllers
{
    [ApiController]
    [Route("auth")]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;
        private readonly AuthCookieService _cookieService;
        private readonly IRefreshTokenRepository _refreshTokenRepo;
        private readonly IUserRepository _userRepo;
        private readonly ILogger<AuthController> _logger;

        public AuthController(TokenService tokenService, AuthCookieService cookieService,
            IRefreshTokenRepository refreshTokenRepo, IUserRepository userRepo, ILogger<AuthController> logger)
        {
            _tokenService = tokenService;
            _cookieService = cookieService;
            _refreshTokenRepo = refreshTokenRepo;
            _userRepo = userRepo;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var user = await _userRepo.CreateUserAsync(request.Email, request.Password,
                request.FirstName, request.LastName, new[] { "User" });

            if (user == null)
                return BadRequest(new { error = "Registration failed", message = "Email exists or password requirements not met" });

            var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, user.Roles);
            var refreshToken = _tokenService.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                TokenHash = _tokenService.HashRefreshToken(refreshToken),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                DeviceInfo = Request.Headers["User-Agent"].ToString()
            };

            await _refreshTokenRepo.SaveAsync(refreshTokenEntity);

            _cookieService.SetAccessTokenCookie(Response, accessToken);
            _cookieService.SetRefreshTokenCookie(Response, refreshToken);
            _cookieService.SetXsrfTokenCookie(Response);

            _logger.LogInformation("User registered: {UserId}", user.Id);

            return Ok(new { message = "Registration successful", user = new { user.Id, user.Email, user.Roles } });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _userRepo.ValidateCredentialsAsync(request.Email, request.Password);
            if (user == null)
                return Unauthorized(new { error = "Invalid credentials" });

            var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, user.Roles);
            var refreshToken = _tokenService.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                TokenHash = _tokenService.HashRefreshToken(refreshToken),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                DeviceInfo = Request.Headers["User-Agent"].ToString()
            };

            await _refreshTokenRepo.SaveAsync(refreshTokenEntity);

            _cookieService.SetAccessTokenCookie(Response, accessToken);
            _cookieService.SetRefreshTokenCookie(Response, refreshToken);
            _cookieService.SetXsrfTokenCookie(Response);

            _logger.LogInformation("User logged in: {UserId}", user.Id);

            return Ok(new { message = "Login successful", user = new { user.Id, user.Email, user.Roles } });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = _cookieService.GetRefreshToken(Request);
            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized(new { error = "Refresh token not found" });

            var tokenHash = _tokenService.HashRefreshToken(refreshToken);
            var storedToken = await _refreshTokenRepo.GetByHashAsync(tokenHash);

            if (storedToken == null || !storedToken.IsValid())
                return Unauthorized(new { error = "Invalid or expired refresh token" });

            var user = await _userRepo.GetByIdAsync(storedToken.UserId);
            if (user == null)
                return Unauthorized(new { error = "User not found" });

            var newAccessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, user.Roles);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            storedToken.IsRevoked = true;
            storedToken.UsedAt = DateTime.UtcNow;
            storedToken.ReplacedByTokenHash = _tokenService.HashRefreshToken(newRefreshToken);
            await _refreshTokenRepo.UpdateAsync(storedToken);

            var newRefreshTokenEntity = new RefreshToken
            {
                TokenHash = _tokenService.HashRefreshToken(newRefreshToken),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                DeviceInfo = Request.Headers["User-Agent"].ToString()
            };

            await _refreshTokenRepo.SaveAsync(newRefreshTokenEntity);

            _cookieService.SetAccessTokenCookie(Response, newAccessToken);
            _cookieService.SetRefreshTokenCookie(Response, newRefreshToken);
            _cookieService.SetXsrfTokenCookie(Response);

            _logger.LogInformation("Tokens refreshed for user: {UserId}", user.Id);

            return Ok(new { message = "Tokens refreshed successfully" });
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = _cookieService.GetRefreshToken(Request);
            if (!string.IsNullOrEmpty(refreshToken))
            {
                var tokenHash = _tokenService.HashRefreshToken(refreshToken);
                var storedToken = await _refreshTokenRepo.GetByHashAsync(tokenHash);
                if (storedToken != null)
                {
                    storedToken.IsRevoked = true;
                    await _refreshTokenRepo.UpdateAsync(storedToken);
                }
            }

            _cookieService.ClearAuthCookies(Response);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("User logged out: {UserId}", userId);

            return Ok(new { message = "Logout successful" });
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null)
                return NotFound();

            return Ok(new { user.Id, user.Email, user.Roles, user.FirstName, user.LastName });
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
    }
}
