using System;

namespace MintIQ.DTOs
{
    public class RecommendationDTO
    {
        public int CoinId { get; set; }
        public string CoinName { get; set; }
        public string Country { get; set; }
        public int Year { get; set; }
        public decimal Nominal { get; set; }
        public string Currency { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public float Score { get; set; }

        public string ImageObversePath => $"/Parsed/UaCoins/Ukraine/{CoinId}/{CoinId}_obverse.jpg";
        public string ImageReversePath => $"/Parsed/UaCoins/Ukraine/{CoinId}/{CoinId}_reverse.jpg";
    }
}
