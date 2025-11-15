using Microsoft.EntityFrameworkCore;
using RateLimiter.Data;
using RateLimiter.Model;
using RateLimiter.Shared;

namespace RateLimiter.Services
{
    public sealed class EfFixedWindowRateLimiterService : IRateLimiterService
    {
        private readonly IDbContextFactory<RateLimitingDbContext> _contextFactory;
        private readonly int _permitLimit;
        private readonly TimeSpan _window;

        public EfFixedWindowRateLimiterService(
            IDbContextFactory<RateLimitingDbContext> contextFactory,
            int permitLimit,
            TimeSpan window)
        {
            _contextFactory = contextFactory;
            _permitLimit = permitLimit;
            _window = window;
        }

        public async ValueTask<RateLimitResult> AcquireAsync(string key,int permitCount = 1, CancellationToken cancellationToken = default)
        {
            // Basic retry for concurrency conflicts
            const int maxRetries = 3;

            for (var attempt = 0; attempt < maxRetries; attempt++)
            {
                await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

                var now = DateTime.UtcNow;
                var windowStart = GetWindowStart(now, _window);

                // Wrap the whole operation in a transaction
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                var counter = await db.FixedWindowCounters.SingleOrDefaultAsync(x => x.Key == key && x.WindowStartUtc == windowStart,cancellationToken);

                if (counter is null)
                {
                    counter = new FixedWindowCounter
                    {
                        Key = key,
                        WindowStartUtc = windowStart,
                        Count = 0
                    };
                    await db.FixedWindowCounters.AddAsync(counter, cancellationToken);
                }

                var newCount = counter.Count + permitCount;

                if (newCount > _permitLimit)
                {
                    // Block
                    var retryAfter = (counter.WindowStartUtc + _window) - now;
                    await tx.RollbackAsync(cancellationToken);

                    if (retryAfter < TimeSpan.Zero)
                        retryAfter = TimeSpan.Zero;

                    return new RateLimitResult(
                        IsAllowed: false,
                        RetryAfter: retryAfter);
                }

                counter.Count = newCount;

                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);

                    var remaining = _permitLimit - newCount;
                    // You can expose remaining in headers from middleware if you want
                    return new RateLimitResult(
                        IsAllowed: true,
                        RetryAfter: null);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Another request updated the row; retry
                    await tx.RollbackAsync(cancellationToken);
                    // loop and retry
                }
            }

            // If we exhausted retries, fail closed (block)
            return new RateLimitResult(
                IsAllowed: false,
                RetryAfter: TimeSpan.FromSeconds(1));
        }

        private static DateTime GetWindowStart(DateTime now, TimeSpan window)
        {
            var ticks = now.Ticks / window.Ticks;
            return new DateTime(ticks * window.Ticks, DateTimeKind.Utc);
        }
    }
}
