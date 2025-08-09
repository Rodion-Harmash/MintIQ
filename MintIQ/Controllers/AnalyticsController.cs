using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MintIQ.Data;
using MintIQ.DTOs;
using MintIQ.ML;
using MintIQ.Services;
using System.Threading.Tasks;

namespace MintIQ.Controllers
{
    public class AnalyticsController : Controller
    {
        private readonly MintIQDbContext _context;
        private readonly MLService _mlService;
        private readonly RecommendationService _recommendationService;

        public AnalyticsController(MintIQDbContext context, MLService mlService, RecommendationService recommendationService)
        {
            _context = context;
            _mlService = mlService;
            _recommendationService = recommendationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int coinId)
        {
            // 1. Отримуємо монету
            var coin = await _context.Coins
                .Include(c => c.Country)
                .Include(c => c.Metal)
                .Include(c => c.Currency)
                .FirstOrDefaultAsync(c => c.Id == coinId);

            if (coin == null)
                return NotFound();

            // 2. Отримуємо останню ціну
            var latestPrice = await _context.CoinPrices
                .Where(p => p.CoinId == coinId)
                .OrderByDescending(p => p.LastUpdated)
                .Select(p => (decimal?)p.Price)
                .FirstOrDefaultAsync();

            // 3. Отримуємо прогноз
            var forecast = await _mlService.GetForecastWithScoreAsync(coinId);

            // 4. Повертаємо модель у View
            return View("Index", new CoinDetailsDTO
            {
                Coin = coin,
                LatestPrice = latestPrice,
                Forecast = new ForecastResultDTO
                {
                    Forecasts = forecast.Forecasts,
                    Score = forecast.Score
                }
            });
        }
    }
}
