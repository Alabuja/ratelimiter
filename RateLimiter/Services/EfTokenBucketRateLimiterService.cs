using Microsoft.EntityFrameworkCore;
using RateLimiter.Data;
using RateLimiter.Model;
using RateLimiter.Shared;

namespace RateLimiter.Services
{
    public sealed class EfTokenBucketRateLimiterService : IRateLimiterService
    {
        private readonly IDbContextFactory<RateLimitingDbContext> _contextFactory;
        private readonly int _tokenLimit;
        private readonly int _tokensPerPeriod;
        private readonly TimeSpan _replenishmentPeriod;

        public EfTokenBucketRateLimiterService(
            IDbContextFactory<RateLimitingDbContext> contextFactory,
            int tokenLimit,
            int tokensPerPeriod,
            TimeSpan replenishmentPeriod)
        {
            _contextFactory = contextFactory;
            _tokenLimit = tokenLimit;
            _tokensPerPeriod = tokensPerPeriod;
            _replenishmentPeriod = replenishmentPeriod;
        }

        public async ValueTask<RateLimitResult> AcquireAsync(
            string key,
            int permitCount = 1,
            CancellationToken cancellationToken = default)
        {
            const int maxRetries = 3;

            for (var attempt = 0; attempt < maxRetries; attempt++)
            {
                await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                var now = DateTime.UtcNow;

                var state = await db.TokenBucketStates
                    .SingleOrDefaultAsync(x => x.Key == key, cancellationToken);

                if (state is null)
                {
                    state = new TokenBucketState
                    {
                        Key = key,
                        Tokens = _tokenLimit,
                        LastRefillUtc = now
                    };
                    await db.TokenBucketStates.AddAsync(state, cancellationToken);
                }

                // Refill tokens based on how much time has passed
                var elapsed = now - state.LastRefillUtc;
                if (elapsed > TimeSpan.Zero)
                {
                    var periods = (int)(elapsed.Ticks / _replenishmentPeriod.Ticks);
                    if (periods > 0)
                    {
                        var tokensToAdd = periods * _tokensPerPeriod;
                        state.Tokens = Math.Min(_tokenLimit, state.Tokens + tokensToAdd);
                        state.LastRefillUtc = state.LastRefillUtc.AddTicks(periods * _replenishmentPeriod.Ticks);
                    }
                }

                if (state.Tokens < permitCount)
                {
                    // Not enough tokens, compute retry-after based on next replenishment
                    var nextRefill = state.LastRefillUtc + _replenishmentPeriod;
                    var retryAfter = nextRefill - now;
                    if (retryAfter < TimeSpan.Zero)
                        retryAfter = TimeSpan.Zero;

                    await tx.RollbackAsync(cancellationToken);

                    return new RateLimitResult(
                        IsAllowed: false,
                        RetryAfter: retryAfter);
                }

                state.Tokens -= permitCount;

                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);

                    return new RateLimitResult(
                        IsAllowed: true,
                        RetryAfter: null);
                }
                catch (DbUpdateConcurrencyException)
                {
                    await tx.RollbackAsync(cancellationToken);
                    // retry
                }
            }

            return new RateLimitResult(
                IsAllowed: false,
                RetryAfter: TimeSpan.FromSeconds(1));
        }
    }
}
