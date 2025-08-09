using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MintIQ.Models;

namespace MintIQ.Data
{
    public static class SeedData
    {
        public static void Initialize(MintIQDbContext context)
        {
            var datasetPath = "Parsed/ua_coins_dataset.csv";
            var priceHistoryPath = "Parsed/ua_coins_price_history.csv";

            var countries = LoadCountries(datasetPath);
            foreach (var c in countries)
            {
                if (!context.Countries.Any(x => x.Name == c.Name))
                    context.Countries.Add(c);
            }
            context.SaveChanges();

            var metals = LoadMetals(datasetPath);
            foreach (var m in metals)
            {
                if (!context.Metals.Any(x => x.Name == m.Name))
                    context.Metals.Add(m);
            }
            context.SaveChanges();

            var currencies = LoadCurrencies(datasetPath, context);
            foreach (var c in currencies)
            {
                if (!context.Currencies.Any(x => x.Name == c.Name && x.CountryId == c.CountryId))
                    context.Currencies.Add(c);
            }
            context.SaveChanges();

            var coins = LoadCoins(datasetPath, context);
            Console.WriteLine($"Total coins: {coins.Count}");

            var existingCoinIds = context.Coins.AsNoTracking().Select(c => c.Id).ToHashSet();
            int batchSize = 500;

            for (int i = 0; i < coins.Count; i += batchSize)
            {
                var batch = coins.Skip(i).Take(batchSize)
                    .Where(c => !existingCoinIds.Contains(c.Id))
                    .ToList();

                context.Coins.AddRange(batch);
                context.SaveChanges();
                Console.WriteLine($"Inserted coins batch {i / batchSize + 1} ({batch.Count} new)");
            }

            var history = LoadPriceHistory(priceHistoryPath, context);
            Console.WriteLine($"Total price history records: {history.Count}");

            var existingPairs = new HashSet<(int, DateTime)>(
                context.PriceHistories.AsNoTracking()
                .Select(ph => new ValueTuple<int, DateTime>(ph.CoinId, ph.DateRecorded))
            );

            for (int i = 0; i < history.Count; i += batchSize)
            {
                var batch = history.Skip(i).Take(batchSize)
                    .Where(h => !existingPairs.Contains((h.CoinId, h.DateRecorded)))
                    .ToList();

                context.PriceHistories.AddRange(batch);
                context.SaveChanges();
                Console.WriteLine($"Inserted price history batch {i / batchSize + 1} ({batch.Count} new)");
            }

            Console.WriteLine("Generating CoinPrice table (optimized)...");

            var coinIds = context.Coins
                .AsNoTracking()
                .Select(c => c.Id)
                .ToList();

            var existingCoinPriceKeys = context.CoinPrices
                .AsNoTracking()
                .Select(p => new { p.CoinId, p.LastUpdated })
                .ToHashSet();

            for (int i = 0; i < coinIds.Count; i += batchSize)
            {
                var batchIds = coinIds.Skip(i).Take(batchSize).ToList();

                var batchPrices = context.PriceHistories
                    .AsNoTracking()
                    .Where(ph => batchIds.Contains(ph.CoinId))
                    .OrderByDescending(ph => ph.DateRecorded)
                    .ToList()
                    .GroupBy(ph => ph.CoinId)
                    .SelectMany(g => g.Take(2))
                    .ToList();

                var coinPriceEntities = batchPrices
                    .Where(p => !existingCoinPriceKeys.Contains(new { p.CoinId, LastUpdated = p.DateRecorded }))
                    .Select(p => new CoinPrice
                    {
                        CoinId = p.CoinId,
                        CurrencyId = p.CurrencyId,
                        Price = p.Price,
                        LastUpdated = p.DateRecorded
                    })
                    .ToList();

                context.CoinPrices.AddRange(coinPriceEntities);
                context.SaveChanges();

                Console.WriteLine($"Inserted coin price batch {i / batchSize + 1} ({coinPriceEntities.Count})");
            }

            Console.WriteLine("Seed complete.");
        }

        private static List<Country> LoadCountries(string path) =>
            File.ReadAllLines(path)
                .Skip(1)
                .Select(l => l.Split(';')[2].Trim())
                .Distinct()
                .Select(name => new Country { Name = name, IsHistorical = false })
                .ToList();

        private static List<Metal> LoadMetals(string path) =>
            File.ReadAllLines(path)
                .Skip(1)
                .Select(l => l.Split(';')[4].Trim())
                .Distinct()
                .Select(name => new Metal { Name = name, IsPrecious = name is "золото" or "срібло" })
                .ToList();

        private static List<Currency> LoadCurrencies(string path, MintIQDbContext context)
        {
            var lines = File.ReadAllLines(path).Skip(1);
            var currencies = new List<Currency>();

            foreach (var line in lines)
            {
                var values = line.Split(';');
                if (values.Length < 10) continue;

                string name = values[8].Trim();
                string code = name == "гривня" ? "UAH" : "UAK";
                string symbol = "₴";
                string countryName = values[2].Trim();

                var country = context.Countries.FirstOrDefault(c => c.Name == countryName);
                if (country == null) continue;

                if (!currencies.Any(c => c.Name == name && c.CountryId == country.Id))
                {
                    currencies.Add(new Currency
                    {
                        Name = name,
                        Code = code,
                        Symbol = symbol,
                        CountryId = country.Id
                    });
                }
            }

            return currencies;
        }

        private static List<Coin> LoadCoins(string path, MintIQDbContext context)
        {
            var result = new List<Coin>();

            var countries = context.Countries.AsNoTracking().ToDictionary(c => c.Name.Trim());
            var metals = context.Metals.AsNoTracking().ToDictionary(m => m.Name.Trim());
            var currencies = context.Currencies.AsNoTracking().ToDictionary(c => c.Name.Trim());

            foreach (var line in File.ReadAllLines(path).Skip(1))
            {
                var values = line.Split(';');
                if (values.Length < 12) continue;

                try
                {
                    string countryName = values[2].Trim();
                    string metalName = values[4].Trim();
                    string currencyName = values[8].Trim();

                    if (!countries.TryGetValue(countryName, out var country) ||
                        !metals.TryGetValue(metalName, out var metal) ||
                        !currencies.TryGetValue(currencyName, out var currency))
                        continue;

                    var rawName = values[1].Trim();
                    var cleanName = rawName.Contains(',') ? rawName.Split(',')[0].Trim() : rawName;

                    result.Add(new Coin
                    {
                        Id = int.Parse(values[0]),
                        Name = cleanName,
                        Year = int.Parse(values[3]),
                        CountryId = country.Id,
                        MetalId = metal.Id,
                        CurrencyId = currency.Id,
                        Weight = decimal.TryParse(values[5], NumberStyles.Any, CultureInfo.InvariantCulture, out var w) ? w : 0,
                        Diameter = decimal.TryParse(values[6], NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0,
                        Nominal = decimal.TryParse(values[7], NumberStyles.Any, CultureInfo.InvariantCulture, out var n) ? n : 0,
                        Mintage = int.TryParse(values[9].Replace(" ", "").Split('(')[0], out var m) ? m : 0,
                        ImageFolder = Path.GetFileNameWithoutExtension(values[10].Trim())
                    });
                }
                catch
                {
                    continue;
                }
            }

            return result;
        }

        private static List<PriceHistory> LoadPriceHistory(string path, MintIQDbContext context)
        {
            var result = new List<PriceHistory>();

            var coinsDict = context.Coins.AsNoTracking().ToDictionary(c => c.Id);

            foreach (var line in File.ReadAllLines(path).Skip(1))
            {
                var values = line.Split(';');
                if (values.Length < 4) continue;

                if (!int.TryParse(values[0], out int coinId) ||
                    !DateTime.TryParse(values[1], out var parsedDate) ||
                    !decimal.TryParse(values[2], NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                    continue;

                var date = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);

                if (price <= 0 || price > 10_000_000) continue;
                if (!coinsDict.TryGetValue(coinId, out var coin)) continue;

                result.Add(new PriceHistory
                {
                    CoinId = coin.Id,
                    CurrencyId = coin.CurrencyId,
                    Price = price,
                    DateRecorded = date
                });
            }

            return result;
        }
    }
}
