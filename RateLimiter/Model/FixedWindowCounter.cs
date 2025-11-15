using System.ComponentModel.DataAnnotations;

namespace RateLimiter.Model
{
    public class FixedWindowCounter
    {
        public int Id { get; set; }

        [MaxLength(200)]
        public string Key { get; set; } = null!;

        public DateTime WindowStartUtc { get; set; }

        public int Count { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}
