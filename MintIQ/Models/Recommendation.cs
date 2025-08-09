using System;
using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class Recommendation
    {
        public int Id { get; set; }

        [Required]
        public int UserProfileId { get; set; }

        public UserProfile UserProfile { get; set; }

        [Required]
        public int CoinId { get; set; }

        public Coin Coin { get; set; }

        public double Score { get; set; }

        public DateTime RecommendedAt { get; set; } = DateTime.UtcNow;
    }
}
