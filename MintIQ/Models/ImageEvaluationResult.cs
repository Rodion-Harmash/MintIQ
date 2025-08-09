using System;
using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class ImageEvaluationResult
    {
        public int Id { get; set; }

        [Required]
        public int UserProfileId { get; set; }

        public UserProfile UserProfile { get; set; }

        [Required]
        public string UploadedImagePath { get; set; }

        public int? CoinId { get; set; }

        public Coin Coin { get; set; }

        public string DetectedQuality { get; set; }

        public decimal? EstimatedPrice { get; set; }

        public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;
    }
}
