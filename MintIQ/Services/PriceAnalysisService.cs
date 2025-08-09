using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MintIQ.Data;
using MintIQ.Models;
using MintIQ.ML;

namespace MintIQ.Services
{
    public class PriceAnalysisService
    {
        private readonly MintIQDbContext _context;
        private readonly MLService _mlService;

        public PriceAnalysisService(MintIQDbContext context, MLService mlService)
        {
            _context = context;
            _mlService = mlService;
        }

        // Отримати середню актуальну ціну монети
        public async Task<decimal?> GetAveragePriceAsync(int coinId)
        {
            var prices = await _context.CoinPrices
                .Where(p => p.CoinId == coinId)
                .Select(p => p.Price)
                .ToListAsync();

            if (prices.Count == 0)
                return null;

            return prices.Average();
        }

        // Отримати повну історію змін цін монети
        public async Task<List<(DateTime date, decimal price)>> GetPriceHistoryAsync(int coinId)
        {
            var history = await _context.PriceHistories
                .Where(h => h.CoinId == coinId)
                .OrderBy(h => h.DateRecorded)
                .Select(h => new { h.DateRecorded, h.Price })
                .ToListAsync();

            return history.Select(h => (h.DateRecorded, h.Price)).ToList();
        }

        // Отримати прогноз тренду ціни монети (з використанням ML)
        public async Task<string> GetTrendPredictionAsync(int coinId)
        {
            var historyCount = await _context.PriceHistories
                .Where(h => h.CoinId == coinId)
                .CountAsync();

            if (historyCount < 5)
                return "Недостатньо даних для прогнозу";

            var delta = await _mlService.PredictPriceTrendAsync(coinId);

            return delta switch
            {
                > 0.05f => "Ймовірне зростання",
                < -0.05f => "Ймовірне падіння",
                _ => "Стабільна динаміка"
            };
        }

        public decimal? GetPreviousPrice(int coinId, decimal currentPrice)
        {
            var prices = _context.CoinPrices
                .Where(p => p.CoinId == coinId)
                .OrderByDescending(p => p.LastUpdated)
                .ToList();

            if (prices.Count < 2)
                return null;

            var previous = prices.Skip(1).FirstOrDefault(); // Пропускаємо найновішу
            return previous?.Price;
        }


    }
}
