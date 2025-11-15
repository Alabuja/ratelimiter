using Microsoft.Extensions.Options;
using RateLimiter.Model;
using System.Net.Http.Headers;
using System.Net;
using Microsoft.EntityFrameworkCore;
using RateLimiter.Data;
using RateLimiter.Services;
using RateLimiter.Shared;

namespace RateLimiter.helper;

public static class DependencyService
{
    public static void AddBusinessDependencies(this IServiceCollection services, AppSettingsModel appSettings)
    {
        services.AddSingleton<AppSettingsModel>(sp => sp.GetRequiredService<IOptions<AppSettingsModel>>().Value);

        // Fixed Window: 100 req / minute / key
        services.AddSingleton<IRateLimiterService>(sp =>
        {
            var factory = sp.GetRequiredService<IDbContextFactory<RateLimitingDbContext>>();
            return new EfFixedWindowRateLimiterService(
                factory,
                permitLimit: 100,
                window: TimeSpan.FromMinutes(1));
        });

        // OR Token Bucket:
        //services.AddSingleton<IRateLimiterService>(sp =>
        //{
        //    var factory = sp.GetRequiredService<IDbContextFactory<RateLimitingDbContext>>();
        //    return new EfTokenBucketRateLimiterService(
        //        factory,
        //        tokenLimit: 50,
        //        tokensPerPeriod: 10,
        //        replenishmentPeriod: TimeSpan.FromSeconds(1));
        //});

        // OR Sliding Window:
        //services.AddSingleton<IRateLimiterService>(sp =>
        //{
        //    var factory = sp.GetRequiredService<IDbContextFactory<RateLimitingDbContext>>();
        //    return new EfSlidingWindowRateLimiterService(
        //        factory,
        //        permitLimit: 100,
        //        window: TimeSpan.FromMinutes(1));
        //});

    }
}
