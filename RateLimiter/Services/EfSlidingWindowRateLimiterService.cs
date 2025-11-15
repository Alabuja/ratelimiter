using Microsoft.EntityFrameworkCore;
using RateLimiter.Data;
using RateLimiter.Model;
using RateLimiter.Shared;

namespace RateLimiter.Services
{
    public sealed class EfSlidingWindowRateLimiterService : IRateLimiterService
    {
        private readonly IDbContextFactory<RateLimitingDbContext> _contextFactory;
        private readonly int _permitLimit;
        private readonly TimeSpan _window;

        public EfSlidingWindowRateLimiterService(
            IDbContextFactory<RateLimitingDbContext> contextFactory,
            int permitLimit,
            TimeSpan window)
        {
            _contextFactory = contextFactory;
            _permitLimit = permitLimit;
            _window = window;
        }

        public async ValueTask<RateLimitResult> AcquireAsync(
            string key,
            int permitCount = 1,
            CancellationToken cancellationToken = default)
        {
            await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

            var now = DateTime.UtcNow;
            var windowStart = now - _window;

            // Clean up old entries occasionally (optional, or use a background job)
            // You can decide how aggressive you want this to be.
            // Not doing it on every request in real life is better.

            // Count hits in the last window
            var currentCount = await db.SlidingWindowHits
                .Where(x => x.Key == key && x.TimestampUtc >= windowStart)
                .CountAsync(cancellationToken);

            if (currentCount + permitCount > _permitLimit)
            {
                // Block this request
                await tx.RollbackAsync(cancellationToken);

                // Rough estimate: retry after difference to full window
                var retryAfter = _window;
                return new RateLimitResult(
                    IsAllowed: false,
                    RetryAfter: retryAfter);
            }

            // Log this hit
            var hit = new SlidingWindowHit
            {
                Key = key,
                TimestampUtc = now
            };

            await db.SlidingWindowHits.AddAsync(hit, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return new RateLimitResult(
                IsAllowed: true,
                RetryAfter: null);
        }
    }
}
