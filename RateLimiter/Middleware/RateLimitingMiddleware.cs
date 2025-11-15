namespace RateLimiter.Middleware
{
    using Microsoft.AspNetCore.Http;
    using RateLimiter.Shared;
    using System;
    using System.Threading.Tasks;

    public class RateLimitingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IRateLimiterService _rateLimiter;

        public RateLimitingMiddleware(RequestDelegate next, IRateLimiterService rateLimiter)
        {
            _next = next;
            _rateLimiter = rateLimiter;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var key = BuildClientKey(context);

            var result = await _rateLimiter.AcquireAsync(key);

            if (!result.IsAllowed)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                if (result.RetryAfter is { } retry)
                {
                    context.Response.Headers["Retry-After"] =
                        ((int)Math.Ceiling(retry.TotalSeconds)).ToString();
                }

                await context.Response.WriteAsync("Too many requests. Please try again later.");
                return;
            }

            await _next(context);
        }

        private static string BuildClientKey(HttpContext context)
        {
            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var path = context.Request.Path.Value ?? "/";
            return $"{ip}:{path}";
        }
    }

    public static class RateLimitingMiddlewareExtensions
    {
        public static IApplicationBuilder UseSqlRateLimiter(this IApplicationBuilder app)
            => app.UseMiddleware<RateLimitingMiddleware>();
    }

}
