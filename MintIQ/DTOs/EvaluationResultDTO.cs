using System;

namespace MintIQ.DTOs
{
    public class EvaluationResultDTO
    {
        public int CoinId { get; set; }
        public string DetectedQuality { get; set; }
        public decimal? EstimatedPrice { get; set; }
        public DateTime EvaluatedAt { get; set; }
    }
}
