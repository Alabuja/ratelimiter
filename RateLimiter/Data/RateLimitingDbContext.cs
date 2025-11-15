using Microsoft.EntityFrameworkCore;
using RateLimiter.Model;

namespace RateLimiter.Data;

public class RateLimitingDbContext : DbContext
{
    public RateLimitingDbContext(DbContextOptions<RateLimitingDbContext> options)
    : base(options)
    {
    }

    public DbSet<FixedWindowCounter> FixedWindowCounters => Set<FixedWindowCounter>();
    public DbSet<TokenBucketState> TokenBucketStates => Set<TokenBucketState>();
    public DbSet<SlidingWindowHit> SlidingWindowHits => Set<SlidingWindowHit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<FixedWindowCounter>()
            .HasIndex(x => new { x.Key, x.WindowStartUtc });

        modelBuilder.Entity<TokenBucketState>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<SlidingWindowHit>()
            .HasIndex(x => new { x.Key, x.TimestampUtc });
    }
}
