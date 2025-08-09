using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MintIQ.Data;
using MintIQ.Models;
using MintIQ.DTOs;

namespace MintIQ.Services
{
    public class CatalogService
    {
        private readonly MintIQDbContext _context;

        public CatalogService(MintIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<Coin>> SearchAndFilterCoinsAsync(
            string searchQuery = null,
            List<int> countryIds = null,
            List<int> metalIds = null,
            List<int> currencyIds = null,
            List<decimal> nominalValues = null,
            decimal? priceMin = null,
            decimal? priceMax = null,
            int? year = null,
            int page = 1,
            int pageSize = 8)
        {
            var query = from c in _context.Coins
                        join price in _context.CoinPrices
                            on c.Id equals price.CoinId into priceGroup
                        from latestPrice in priceGroup.OrderByDescending(p => p.LastUpdated).Take(1).DefaultIfEmpty()
                        select new Coin
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Year = c.Year,
                            CountryId = c.CountryId,
                            MetalId = c.MetalId,
                            CurrencyId = c.CurrencyId,
                            Weight = c.Weight,
                            Diameter = c.Diameter,
                            Nominal = c.Nominal,
                            ImageFolder = c.ImageFolder,
                            Mintage = c.Mintage,
                            Country = c.Country,
                            Metal = c.Metal,
                            Currency = c.Currency,
                            Prices = latestPrice != null ? new List<CoinPrice> { latestPrice } : new List<CoinPrice>()
                        };

            if (!string.IsNullOrWhiteSpace(searchQuery))
                query = query.Where(c => EF.Functions.ILike(c.Name, $"%{searchQuery}%"));

            if (countryIds?.Any() == true)
                query = query.Where(c => countryIds.Contains(c.CountryId));

            if (metalIds?.Any() == true)
                query = query.Where(c => metalIds.Contains(c.MetalId));

            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            if (nominalValues?.Any() == true)
                query = query.Where(c => nominalValues.Contains(c.Nominal));

            if (year.HasValue)
                query = query.Where(c => c.Year == year);

            if (priceMin.HasValue || priceMax.HasValue)
            {
                query = query.Where(c => c.Prices.Any());
                query = query.Where(c =>
                    (!priceMin.HasValue || c.Prices.First().Price >= priceMin) &&
                    (!priceMax.HasValue || c.Prices.First().Price <= priceMax));
            }

            return await query
                .OrderBy(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<int> CountFilteredCoinsAsync(
            string searchQuery = null,
            List<int> countryIds = null,
            List<int> metalIds = null,
            List<int> currencyIds = null,
            List<decimal> nominalValues = null,
            decimal? priceMin = null,
            decimal? priceMax = null,
            int? year = null)
        {
            var query = _context.Coins.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchQuery))
                query = query.Where(c => EF.Functions.ILike(c.Name, $"%{searchQuery}%"));

            if (countryIds?.Any() == true)
                query = query.Where(c => countryIds.Contains(c.CountryId));

            if (metalIds?.Any() == true)
                query = query.Where(c => metalIds.Contains(c.MetalId));

            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            if (nominalValues?.Any() == true)
                query = query.Where(c => nominalValues.Contains(c.Nominal));

            if (year.HasValue)
                query = query.Where(c => c.Year == year);

            if (priceMin.HasValue || priceMax.HasValue)
            {
                var priceFilter = _context.CoinPrices
                    .GroupBy(p => p.CoinId)
                    .Select(g => g.OrderByDescending(p => p.LastUpdated).FirstOrDefault())
                    .Where(p => (!priceMin.HasValue || p.Price >= priceMin) && (!priceMax.HasValue || p.Price <= priceMax))
                    .Select(p => p.CoinId);

                query = query.Where(c => priceFilter.Contains(c.Id));
            }

            return await query.CountAsync();
        }

        public async Task<List<decimal>> GetAllNominalsForCurrencyAsync(List<int> currencyIds = null)
        {
            var query = _context.Coins.AsQueryable();
            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            return await query.Select(c => c.Nominal).Distinct().OrderBy(n => n).ToListAsync();
        }

        public async Task<List<int>> GetAllYearsAsync(List<int> currencyIds = null)
        {
            var query = _context.Coins.AsQueryable();
            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            return await query.Select(c => c.Year).Distinct().OrderByDescending(y => y).ToListAsync();
        }

        public async Task<List<FilterOptionDto>> GetCountryFiltersAsync(List<int> metalIds, List<int> currencyIds, decimal? priceMin, decimal? priceMax)
        {
            var query = _context.Coins.AsQueryable();

            if (metalIds?.Any() == true)
                query = query.Where(c => metalIds.Contains(c.MetalId));

            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            if (priceMin.HasValue || priceMax.HasValue)
            {
                var priceFilter = _context.CoinPrices
                    .GroupBy(p => p.CoinId)
                    .Select(g => g.OrderByDescending(p => p.LastUpdated).FirstOrDefault())
                    .Where(p => (!priceMin.HasValue || p.Price >= priceMin) && (!priceMax.HasValue || p.Price <= priceMax))
                    .Select(p => p.CoinId);

                query = query.Where(c => priceFilter.Contains(c.Id));
            }

            return await query.GroupBy(c => new { c.CountryId, c.Country.Name })
                .Select(g => new FilterOptionDto { Id = g.Key.CountryId, Name = g.Key.Name, Count = g.Count() })
                .OrderBy(g => g.Name)
                .ToListAsync();
        }

        public async Task<List<FilterOptionDto>> GetMetalFiltersAsync(List<int> countryIds, List<int> currencyIds, decimal? priceMin, decimal? priceMax)
        {
            var query = _context.Coins.AsQueryable();

            if (countryIds?.Any() == true)
                query = query.Where(c => countryIds.Contains(c.CountryId));

            if (currencyIds?.Any() == true)
                query = query.Where(c => currencyIds.Contains(c.CurrencyId));

            if (priceMin.HasValue || priceMax.HasValue)
            {
                var priceFilter = _context.CoinPrices
                    .GroupBy(p => p.CoinId)
                    .Select(g => g.OrderByDescending(p => p.LastUpdated).FirstOrDefault())
                    .Where(p => (!priceMin.HasValue || p.Price >= priceMin) && (!priceMax.HasValue || p.Price <= priceMax))
                    .Select(p => p.CoinId);

                query = query.Where(c => priceFilter.Contains(c.Id));
            }

            return await query.GroupBy(c => new { c.MetalId, c.Metal.Name })
                .Select(g => new FilterOptionDto { Id = g.Key.MetalId, Name = g.Key.Name, Count = g.Count() })
                .OrderBy(g => g.Name)
                .ToListAsync();
        }

        public async Task<List<FilterOptionDto>> GetCurrencyFiltersAsync(List<int> countryIds)
        {
            var query = _context.Coins.AsQueryable();
            if (countryIds?.Any() == true)
                query = query.Where(c => countryIds.Contains(c.CountryId));

            return await query.GroupBy(c => new { c.CurrencyId, c.Currency.Name })
                .Select(g => new FilterOptionDto { Id = g.Key.CurrencyId, Name = g.Key.Name, Count = g.Count() })
                .OrderBy(g => g.Name)
                .ToListAsync();
        }

        public async Task<Coin> GetCoinByIdAsync(int id)
        {
            return await _context.Coins
                .Include(c => c.Country)
                .Include(c => c.Metal)
                .Include(c => c.Currency)
                .Include(c => c.Prices)
                .FirstOrDefaultAsync(c => c.Id == id);
        }
    }
}