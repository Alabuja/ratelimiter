using System.ComponentModel.DataAnnotations;

namespace RateLimiter.Model
{
    public class TokenBucketState
    {
        public int Id { get; set; }

        [MaxLength(200)]
        public string Key { get; set; } = null!;

        public int Tokens { get; set; }

        public DateTime LastRefillUtc { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}
