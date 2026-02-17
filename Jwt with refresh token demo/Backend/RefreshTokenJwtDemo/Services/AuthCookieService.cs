using System.Security.Cryptography;

namespace RefreshTokenJwtDemo.Services
{
    public class AuthCookieService
    {
        private readonly IConfiguration _config;
        private const string ACCESS_TOKEN_COOKIE = "access_token";
        private const string REFRESH_TOKEN_COOKIE = "refresh_token";
        private const string XSRF_TOKEN_COOKIE = "XSRF-TOKEN";

        public AuthCookieService(IConfiguration config) => _config = config;

        public void SetAccessTokenCookie(HttpResponse response, string token)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                MaxAge = TimeSpan.FromMinutes(GetAccessTokenLifetimeMinutes()),
                Path = "/",
                IsEssential = true
            };
            response.Cookies.Append(ACCESS_TOKEN_COOKIE, token, options);
        }

        public void SetRefreshTokenCookie(HttpResponse response, string token)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                MaxAge = TimeSpan.FromDays(GetRefreshTokenLifetimeDays()),
                Path = "/auth/refresh",
                IsEssential = true
            };
            response.Cookies.Append(REFRESH_TOKEN_COOKIE, token, options);
        }

        public string SetXsrfTokenCookie(HttpResponse response)
        {
            var xsrfToken = GenerateXsrfToken();
            var options = new CookieOptions
            {
                HttpOnly = false,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                MaxAge = TimeSpan.FromMinutes(GetAccessTokenLifetimeMinutes()),
                Path = "/",
                IsEssential = true
            };
            response.Cookies.Append(XSRF_TOKEN_COOKIE, xsrfToken, options);
            return xsrfToken;
        }

        public string? GetAccessToken(HttpRequest request) => request.Cookies[ACCESS_TOKEN_COOKIE];
        public string? GetRefreshToken(HttpRequest request) => request.Cookies[REFRESH_TOKEN_COOKIE];
        public string? GetXsrfToken(HttpRequest request) => request.Cookies[XSRF_TOKEN_COOKIE];

        public void ClearAuthCookies(HttpResponse response)
        {
            var expiredOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddDays(-1),
                Path = "/"
            };
            response.Cookies.Delete(ACCESS_TOKEN_COOKIE, expiredOptions);
            response.Cookies.Delete(XSRF_TOKEN_COOKIE, expiredOptions);

            var refreshOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddDays(-1),
                Path = "/auth/refresh"
            };
            response.Cookies.Delete(REFRESH_TOKEN_COOKIE, refreshOptions);
        }

        private string GenerateXsrfToken()
        {
            var bytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        private int GetAccessTokenLifetimeMinutes() => _config.GetValue<int>("Auth:AccessTokenLifetimeMinutes", 15);
        private int GetRefreshTokenLifetimeDays() => _config.GetValue<int>("Auth:RefreshTokenLifetimeDays", 7);
    }
}
