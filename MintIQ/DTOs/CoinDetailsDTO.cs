using System.Collections.Generic;
using MintIQ.Models;

namespace MintIQ.DTOs
{
    public class ExchangeRateDto
    {
        public string Date { get; set; } // yyyy-MM-dd
        public decimal USD { get; set; }
        public decimal EUR { get; set; }
    }

    public class CoinDetailsDTO
    {
        public Coin Coin { get; set; }
        public decimal? LatestPrice { get; set; }
        public List<PriceHistory> PriceHistory { get; set; }

        public List<RecommendationDTO> Recommendations { get; set; }

        public List<ExchangeRateDto> ExchangeRates { get; set; }

        public ForecastResultDTO Forecast { get; set; }

    }
}
