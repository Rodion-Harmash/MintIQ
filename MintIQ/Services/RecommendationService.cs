using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using MintIQ.Data;
using MintIQ.Models;
using MintIQ.DTOs;
using MintIQ.ML;

namespace MintIQ.Services
{
    public class RecommendationService
    {
        private readonly MintIQDbContext _context;
        private readonly MLContext _mlContext;
        private readonly ITransformer _model;
        private readonly PredictionEngine<RecommendationInput, RecommendationPrediction> _engine;

        public RecommendationService(MintIQDbContext context)
        {
            _context = context;
            _mlContext = new MLContext();

            var modelPath = Path.Combine("ML_Models", "recommendation_model.zip");
            var logsDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");

            if (!Directory.Exists(logsDir))
                Directory.CreateDirectory(logsDir);

            var logPath = Path.Combine(logsDir, "training.log");

            var lastTrained = RecommenderModelBuilder.GetLastTrainedTime();
            var latestView = _context.ViewHistories
                .OrderByDescending(v => v.ViewedAt)
                .Select(v => (DateTime?)v.ViewedAt)
                .FirstOrDefault();

            if (!File.Exists(modelPath) || (lastTrained.HasValue && latestView >= lastTrained.Value.AddSeconds(1)))
            {
                Task.Run(() =>
                {
                    try
                    {
                        var builder = new RecommenderModelBuilder(_context);
                        builder.TrainAndSaveModel();
                        File.AppendAllText(logPath, $"{DateTime.Now}: Модель навчена по оновленим переглядам\n");
                    }
                    catch (Exception ex)
                    {
                        File.AppendAllText(logPath, $"{DateTime.Now}: Помилка фонової моделі: {ex.Message}\n");
                    }
                });

                _model = null;
                _engine = null;
            }
            else
            {
                using var stream = new FileStream(modelPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                _model = _mlContext.Model.Load(stream, out _);
                _engine = _mlContext.Model.CreatePredictionEngine<RecommendationInput, RecommendationPrediction>(_model);
            }
            File.AppendAllText(logPath, $"{DateTime.Now}: lastTrained = {lastTrained}; latestView = {latestView}\n");

        }

        public async Task GenerateRecommendationsForUserAsync(int userId, int topN = 10)
        {
            if (_engine == null)
                return;

            var allCoinIds = await _context.Coins.Select(c => c.Id).ToListAsync();

            var predictions = allCoinIds.Select(coinId => new
            {
                CoinId = coinId,
                Score = _engine.Predict(new RecommendationInput
                {
                    userId = (uint)userId,
                    coinId = (uint)coinId
                }).Score
            })
            .OrderByDescending(p => p.Score)
            .Take(topN)
            .ToList();

            var existing = _context.Recommendations.Where(r => r.UserProfileId == userId);
            _context.Recommendations.RemoveRange(existing);

            var newRecommendations = predictions.Select(p => new Recommendation
            {
                UserProfileId = userId,
                CoinId = p.CoinId,
                Score = p.Score,
                RecommendedAt = DateTime.UtcNow
            }).ToList();

            await _context.Recommendations.AddRangeAsync(newRecommendations);
            await _context.SaveChangesAsync();
        }

        public async Task<List<RecommendationDTO>> GetRecommendationsForUserAsync(int userId, int count)
        {
            var recommendations = await _context.Recommendations
                .Where(r => r.UserProfileId == userId)
                .Include(r => r.Coin)
                    .ThenInclude(c => c.Country)
                .Include(r => r.Coin)
                    .ThenInclude(c => c.Currency)
                .Include(r => r.Coin)
                    .ThenInclude(c => c.Prices)
                .OrderByDescending(r => r.Score)
                .Take(count)
                .ToListAsync();

            var latestPrices = _context.CoinPrices
                .GroupBy(p => p.CoinId)
                .Select(g => g.OrderByDescending(p => p.LastUpdated).First())
                .ToDictionary(p => p.CoinId, p => p.Price);

            return recommendations.Select(r => new RecommendationDTO
            {
                CoinId = r.Coin.Id,
                CoinName = r.Coin.Name,
                Country = r.Coin.Country.Name,
                Year = r.Coin.Year,
                Nominal = r.Coin.Nominal,
                Currency = r.Coin.Currency.Name,
                ImageUrl = GetImagePath(r.Coin.Id),
                Price = latestPrices.ContainsKey(r.Coin.Id) ? latestPrices[r.Coin.Id] : 0,
                Score = (float)r.Score
            }).ToList();
        }

        public async Task<List<RecommendationDTO>> GetSimilarCoinsAsync(int coinId, int count = 5)
        {
            var baseCoin = await _context.Coins
                .Include(c => c.Country)
                .Include(c => c.Currency)
                .FirstOrDefaultAsync(c => c.Id == coinId);

            if (baseCoin == null)
                return new List<RecommendationDTO>();

            var similar = await _context.Coins
                .Where(c =>
                    c.Id != coinId &&
                    c.CountryId == baseCoin.CountryId &&
                    c.CurrencyId == baseCoin.CurrencyId &&
                    Math.Abs(c.Nominal - baseCoin.Nominal) <= 10)
                .OrderBy(c => Guid.NewGuid())
                .Take(count)
                .Include(c => c.Country)
                .Include(c => c.Currency)
                .ToListAsync();

            var latestPrices = _context.CoinPrices
                .Where(p => similar.Select(c => c.Id).Contains(p.CoinId))
                .GroupBy(p => p.CoinId)
                .Select(g => g.OrderByDescending(p => p.LastUpdated).First())
                .ToDictionary(p => p.CoinId, p => p.Price);

            return similar.Select(c => new RecommendationDTO
            {
                CoinId = c.Id,
                CoinName = c.Name,
                Country = c.Country.Name,
                Year = c.Year,
                Nominal = c.Nominal,
                Currency = c.Currency.Name,
                ImageUrl = GetImagePath(c.Id),
                Price = latestPrices.ContainsKey(c.Id) ? latestPrices[c.Id] : 0,
                Score = 0f
            }).ToList();
        }

        public List<RecommendationDTO> GetTopPopular(int count)
        {
            var popularity = _context.CoinPrices
                .GroupBy(p => p.CoinId)
                .Select(g => new
                {
                    CoinId = g.Key,
                    Count = g.Count(),
                    LatestPrice = g.OrderByDescending(p => p.LastUpdated).First().Price
                })
                .OrderByDescending(x => x.Count)
                .Take(count)
                .ToList();

            var coinIds = popularity.Select(x => x.CoinId).ToHashSet();

            var coins = _context.Coins
                .Where(c => coinIds.Contains(c.Id))
                .Include(c => c.Country)
                .Include(c => c.Currency)
                .ToList();

            return popularity.Select(x =>
            {
                var coin = coins.First(c => c.Id == x.CoinId);
                return new RecommendationDTO
                {
                    CoinId = coin.Id,
                    CoinName = coin.Name,
                    Country = coin.Country.Name,
                    Year = coin.Year,
                    Nominal = coin.Nominal,
                    Currency = coin.Currency.Name,
                    ImageUrl = GetImagePath(coin.Id),
                    Price = x.LatestPrice,
                    Score = 0f
                };
            }).ToList();
        }

        public List<RecommendationDTO> GetTopDiscounted(int count)
        {
            var coinGroups = _context.CoinPrices
                .GroupBy(p => p.CoinId)
                .Where(g => g.Count() >= 2)
                .Select(g => new
                {
                    CoinId = g.Key,
                    Prices = g.OrderByDescending(p => p.LastUpdated).Take(2).ToList()
                })
                .AsEnumerable()
                .Select(x => new
                {
                    CoinId = x.CoinId,
                    Latest = x.Prices[0].Price,
                    Previous = x.Prices[1].Price,
                    Discount = x.Prices[1].Price - x.Prices[0].Price
                })
                .OrderByDescending(x => x.Discount)
                .Take(count)
                .ToList();

            var coinIds = coinGroups.Select(x => x.CoinId).ToHashSet();
            var coins = _context.Coins
                .Where(c => coinIds.Contains(c.Id))
                .Include(c => c.Country)
                .Include(c => c.Currency)
                .ToList();

            return coinGroups.Select(x =>
            {
                var coin = coins.First(c => c.Id == x.CoinId);
                return new RecommendationDTO
                {
                    CoinId = coin.Id,
                    CoinName = coin.Name,
                    Country = coin.Country.Name,
                    Year = coin.Year,
                    Nominal = coin.Nominal,
                    Currency = coin.Currency.Name,
                    ImageUrl = GetImagePath(coin.Id),
                    Price = x.Latest,
                    Score = 0f
                };
            }).ToList();
        }

        private static string GetImagePath(int coinId)
        {
            return $"/Parsed/UaCoins/Ukraine/{coinId}/{coinId}_obverse.jpg";
        }
    }
}
