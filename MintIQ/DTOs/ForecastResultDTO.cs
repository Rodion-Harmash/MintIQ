namespace MintIQ.DTOs
{
    public class ForecastResultDTO
    {
        public float? Score { get; set; }
        public Dictionary<int, TrendForecastDTO> Forecasts { get; set; } = new();

    }
}
