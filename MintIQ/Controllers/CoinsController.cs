using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MintIQ.Data;
using MintIQ.Models;
using MintIQ.DTOs;
using MintIQ.Utils;
using MintIQ.Services;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace MintIQ.Controllers
{
    public class CoinsController : Controller
    {
        private readonly MintIQDbContext _context;
        private readonly RecommendationService _recommendationService;

        public CoinsController(MintIQDbContext context, RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        public async Task<IActionResult> Index(
        string searchQuery,
        List<int> countryIds,
        List<int> metalIds,
        List<int> currencyIds,
        List<decimal> nominalValues,
        decimal? priceMin,
        decimal? priceMax,
        List<int> year,
        string sort,
        bool favoritesOnly = false,
        bool viewedOnly = false)
        {
            int? userId = null;
            if (User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdStr, out int parsed))
                    userId = parsed;
            }

            var baseQuery = _context.Coins
                .Include(c => c.Country)
                .Include(c => c.Metal)
                .Include(c => c.Currency)
                .Include(c => c.Prices)
                .AsQueryable();

            var filteredQuery = baseQuery;

            if (countryIds?.Any() == true)
                filteredQuery = filteredQuery.Where(c => countryIds.Contains(c.CountryId));
            if (metalIds?.Any() == true)
                filteredQuery = filteredQuery.Where(c => metalIds.Contains(c.MetalId));
            if (currencyIds?.Any() == true)
                filteredQuery = filteredQuery.Where(c => currencyIds.Contains(c.CurrencyId));
            if (nominalValues?.Any() == true)
                filteredQuery = filteredQuery.Where(c => nominalValues.Contains(c.Nominal));
            if (year?.Any() == true)
                filteredQuery = filteredQuery.Where(c => year.Contains(c.Year));

            if ((priceMin.HasValue || priceMax.HasValue) && Request.Query["enablePriceFilter"] == "on")
            {
                filteredQuery = filteredQuery.Where(c => c.Prices.Any());
                filteredQuery = filteredQuery.Where(c =>
                    c.Prices.OrderByDescending(p => p.LastUpdated).Take(1).Any(p =>
                        (!priceMin.HasValue || p.Price >= priceMin) &&
                        (!priceMax.HasValue || p.Price <= priceMax)));
            }

            var filteredCoins = await filteredQuery.ToListAsync();

            // === Обране ===
            if (favoritesOnly && userId.HasValue)
            {
                var favCoinIds = await _context.FavoriteCoins
                    .Where(f => f.UserProfileId == userId.Value)
                    .Select(f => f.CoinId)
                    .ToListAsync();

                filteredCoins = filteredCoins
                    .Where(c => favCoinIds.Contains(c.Id))
                    .ToList();
            }

            // === Історія перегляду ===
            if (viewedOnly && userId.HasValue)
            {
                var viewedCoinIds = await _context.ViewHistories
                    .Where(v => v.UserProfileId == userId.Value)
                    .OrderByDescending(v => v.ViewedAt)
                    .Select(v => v.CoinId)
                    .ToListAsync();

                filteredCoins = viewedCoinIds
                    .Distinct()
                    .Select(id => filteredCoins.FirstOrDefault(c => c.Id == id))
                    .Where(c => c != null)
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                var normalizedQuery = searchQuery.Trim().ToLower();

                filteredCoins = filteredCoins.Where(c =>
                    c.Name.ToLower().Contains(normalizedQuery) ||
                    c.Country.Name.ToLower().Contains(normalizedQuery) ||
                    c.Metal.Name.ToLower().Contains(normalizedQuery) ||
                    c.Currency.Name.ToLower().Contains(normalizedQuery) ||
                    c.Year.ToString().Contains(normalizedQuery) ||
                    c.Nominal.ToString().Contains(normalizedQuery) ||
                    ($"{c.Nominal} {UkrainianDeclensionHelper.DeclineCurrency(c.Nominal, c.Currency.Name)}").ToLower().Contains(normalizedQuery)
                ).ToList();
            }

            if (!string.IsNullOrEmpty(sort))
            {
                switch (sort)
                {
                    case "price_asc":
                        filteredCoins = filteredCoins.OrderBy(c =>
                            c.Prices.OrderByDescending(p => p.LastUpdated).FirstOrDefault()?.Price ?? 0).ToList();
                        break;
                    case "price_desc":
                        filteredCoins = filteredCoins.OrderByDescending(c =>
                            c.Prices.OrderByDescending(p => p.LastUpdated).FirstOrDefault()?.Price ?? 0).ToList();
                        break;
                    case "name_asc":
                        filteredCoins = filteredCoins.OrderBy(c => c.Name).ToList();
                        break;
                    case "name_desc":
                        filteredCoins = filteredCoins.OrderByDescending(c => c.Name).ToList();
                        break;
                    case "viewed_desc":
                        // вже враховано вище у viewedOnly
                        break;
                    default:
                        filteredCoins = filteredCoins.OrderBy(c => c.Id).ToList();
                        break;
                }
            }
            else
            {
                filteredCoins = filteredCoins.OrderBy(c => c.Id).ToList();
            }

            // ОКРЕМИЙ запит — без конфлікту з фільтрами
            var allCoins = await _context.Coins.ToListAsync();
            var allCountries = await _context.Countries.ToListAsync();
            var allMetals = await _context.Metals.ToListAsync();
            var allCurrencies = await _context.Currencies.ToListAsync();

            ViewBag.Countries = allCountries
                .Select(c => new FilterOptionDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Count = filteredCoins.Count(x => x.CountryId == c.Id)
                }).ToList();

            ViewBag.Metals = allMetals
                .Select(m => new FilterOptionDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    Count = filteredCoins.Count(x => x.MetalId == m.Id)
                }).ToList();

            ViewBag.Years = allCoins
                .Select(c => c.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .Select(y => new FilterOptionDto
                {
                    Id = y,
                    Name = y.ToString(),
                    Count = filteredCoins.Count(x => x.Year == y)
                }).ToList();

            if (countryIds?.Any() == true)
            {
                ViewBag.Currencies = allCurrencies
                    .Where(c => countryIds.Contains(c.CountryId))
                    .Select(c => new FilterOptionDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Count = filteredCoins.Count(x => x.CurrencyId == c.Id)
                    }).ToList();
            }
            else
            {
                ViewBag.Currencies = new List<FilterOptionDto>();
            }

            if (currencyIds?.Any() == true)
            {
                var allNominals = allCoins
                    .Where(c => currencyIds.Contains(c.CurrencyId))
                    .Select(c => c.Nominal)
                    .Distinct()
                    .ToList();

                ViewBag.Nominals = allNominals
                    .OrderBy(n => n)
                    .Select(n => new FilterOptionDto
                    {
                        Id = (int)n,
                        Name = n.ToString(),
                        Count = filteredCoins.Count(x => x.Nominal == n)
                    }).ToList();
            }
            else
            {
                ViewBag.Nominals = new List<FilterOptionDto>();
            }

            var latestPrices = filteredCoins
                .Where(c => c.Prices.Any())
                .Select(c => c.Prices.OrderByDescending(p => p.LastUpdated).FirstOrDefault())
                .ToList();

            var min = latestPrices.Min(p => (decimal?)p?.Price) ?? 0;
            var max = latestPrices.Max(p => (decimal?)p?.Price) ?? 100000;

            ViewBag.MinPrice = Math.Floor(min);
            ViewBag.MaxPrice = Math.Ceiling(max);

            var model = new CoinListViewModel
            {
                Coins = filteredCoins,
                CurrentPage = 1,
                TotalPages = 1
            };

            var favoriteCoinIds = new List<int>();
            if (userId.HasValue)
            {
                favoriteCoinIds = await _context.FavoriteCoins
                    .Where(f => f.UserProfileId == userId.Value)
                    .Select(f => f.CoinId)
                    .ToListAsync();
            }

            ViewBag.FavoriteCoinIds = favoriteCoinIds;
            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> ToggleFavoriteAjax([FromBody] int coinId)
        {
            if (!User.Identity.IsAuthenticated)
                return Unauthorized(new { success = false, message = "Користувач не авторизований" });

            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId))
                return BadRequest(new { success = false, message = "Помилка ідентифікації користувача" });

            var favorite = await _context.FavoriteCoins
                .FirstOrDefaultAsync(f => f.UserProfileId == userId && f.CoinId == coinId);

            if (favorite != null)
            {
                _context.FavoriteCoins.Remove(favorite);
                await _context.SaveChangesAsync();
                return Ok(new { success = true, isFavorite = false });
            }
            else
            {
                _context.FavoriteCoins.Add(new FavoriteCoin
                {
                    UserProfileId = userId,
                    CoinId = coinId
                });
                await _context.SaveChangesAsync();
                return Ok(new { success = true, isFavorite = true });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CheckFavoriteAjax([FromBody] int coinId)
        {
            if (!User.Identity.IsAuthenticated)
                return Ok(new { isFavorite = false });

            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId))
                return Ok(new { isFavorite = false });

            var isFavorite = await _context.FavoriteCoins
                .AnyAsync(f => f.UserProfileId == userId && f.CoinId == coinId);

            return Ok(new { isFavorite });
        }



        public async Task<IActionResult> Details(int id)
        {
            var coin = await _context.Coins
                .FromSqlRaw(@"SELECT * FROM ""Coins"" WHERE ""Id"" = {0}", id)
                .Include(c => c.Country)
                .Include(c => c.Metal)
                .Include(c => c.Currency)
                .FirstOrDefaultAsync();

            if (coin == null)
                return NotFound();

            var latestPrice = await _context.CoinPrices
                .FromSqlRaw(@"
            SELECT * FROM ""CoinPrices""
            WHERE ""CoinId"" = {0}
            ORDER BY ""LastUpdated"" DESC
            LIMIT 1", id)
                .Select(cp => (decimal?)cp.Price)
                .FirstOrDefaultAsync();

            var history = await _context.PriceHistories
                .FromSqlRaw(@"
            SELECT * FROM ""PriceHistories""
            WHERE ""CoinId"" = {0}
            ORDER BY ""DateRecorded"" ASC", id)
                .ToListAsync();

            var recommendations = await _recommendationService.GetSimilarCoinsAsync(id);
            var exchangeRates = ExchangeRateLoader.LoadFromCsv("Parsed/nbu_exchange_rates.csv");

            // === Запис перегляду монети ===
            int userId = 0;
            if (User.Identity.IsAuthenticated)
                userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);

            _context.ViewHistories.Add(new ViewHistory
            {
                UserProfileId = userId,
                CoinId = id,
                ViewedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(); // гарантовано завершили всі дії з DbContext

            // === Фонове оновлення рекомендацій (окремо, без доступу до _context) ===
            if (userId != 0)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        // ⚠️ ПЕРЕКОНАЙСЯ: цей метод не використовує _context напряму!
                        await _recommendationService.GenerateRecommendationsForUserAsync(userId);
                    }
                    catch
                    {
                        // Ігнор або логування
                    }
                });
            }

            var dto = new CoinDetailsDTO
            {
                Coin = coin,
                LatestPrice = latestPrice,
                PriceHistory = history,
                Recommendations = recommendations,
                ExchangeRates = exchangeRates
            };

            return View(dto);
        }

    }
}
