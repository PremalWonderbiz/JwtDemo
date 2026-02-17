namespace RefreshTokenJwtDemo.Middleware
{
    public class CsrfValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<CsrfValidationMiddleware> _logger;
        private static readonly HashSet<string> MutatingMethods = new() { "POST", "PUT", "PATCH", "DELETE" };
        private static readonly HashSet<string> SkipPaths = new() { "/auth/login", "/auth/register" };

        public CsrfValidationMiddleware(RequestDelegate next, ILogger<CsrfValidationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!MutatingMethods.Contains(context.Request.Method) ||
                SkipPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
            {
                await _next(context);
                return;
            }

            if (!ValidateCsrfToken(context))
            {
                _logger.LogWarning("CSRF validation failed for {Method} {Path}", context.Request.Method, context.Request.Path);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { error = "CSRF validation failed" });
                return;
            }

            await _next(context);
        }

        private bool ValidateCsrfToken(HttpContext context)
        {
            var cookieToken = context.Request.Cookies["XSRF-TOKEN"];
            var headerToken = context.Request.Headers["X-CSRF-TOKEN"].FirstOrDefault();
            return !string.IsNullOrEmpty(cookieToken) &&
                   !string.IsNullOrEmpty(headerToken) &&
                   cookieToken.Equals(headerToken, StringComparison.Ordinal);
        }
    }

    public static class CsrfValidationMiddlewareExtensions
    {
        public static IApplicationBuilder UseCsrfValidation(this IApplicationBuilder builder) =>
            builder.UseMiddleware<CsrfValidationMiddleware>();
    }
}
