using System.ComponentModel.DataAnnotations;

namespace RateLimiter.Model
{
    public class SlidingWindowHit
    {
        public long Id { get; set; }

        [MaxLength(200)]
        public string Key { get; set; } = null!;

        public DateTime TimestampUtc { get; set; }
    }
}
