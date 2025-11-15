namespace RateLimiter.Shared
{
    public sealed record RateLimitResult(
    bool IsAllowed,
    TimeSpan? RetryAfter);

    public interface IRateLimiterService
    {
        ValueTask<RateLimitResult> AcquireAsync(
        string key,
        int permitCount = 1,
        CancellationToken cancellationToken = default);
    }
}
