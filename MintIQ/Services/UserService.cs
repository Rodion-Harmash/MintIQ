using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MintIQ.Data;
using MintIQ.Models;

namespace MintIQ.Services
{
    public class UserService
    {
        private readonly MintIQDbContext _context;

        public UserService(MintIQDbContext context)
        {
            _context = context;
        }

        // Отримати профіль користувача за ID
        public async Task<UserProfile> GetUserByIdAsync(int userId)
        {
            return await _context.UserProfiles
                .Include(u => u.FavoriteCoins)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        // Реєстрація нового користувача
        public async Task<bool> RegisterUserAsync(string username, string email, string passwordHash)
        {
            if (await _context.UserProfiles.AnyAsync(u => u.Email == email))
                return false; // Користувач з такою поштою вже існує

            var user = new UserProfile
            {
                Username = username,
                Email = email,
                PasswordHash = passwordHash,
                RegisteredAt = DateTime.UtcNow,
                Role = "User"
            };

            _context.UserProfiles.Add(user);
            await _context.SaveChangesAsync();
            return true;
        }

        // Авторизація користувача
        public async Task<UserProfile> AuthenticateAsync(string email, string passwordHash)
        {
            return await _context.UserProfiles
                .FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == passwordHash);
        }

        // Додати монету до улюблених
        public async Task<bool> AddFavoriteCoinAsync(int userId, int coinId)
        {
            if (await _context.FavoriteCoins.AnyAsync(fc => fc.UserProfileId == userId && fc.CoinId == coinId))
                return false; // Монета вже в улюблених

            var favorite = new FavoriteCoin
            {
                UserProfileId = userId,
                CoinId = coinId
            };

            _context.FavoriteCoins.Add(favorite);
            await _context.SaveChangesAsync();
            return true;
        }

        // Видалити монету з улюблених
        public async Task<bool> RemoveFavoriteCoinAsync(int userId, int coinId)
        {
            var favorite = await _context.FavoriteCoins
                .FirstOrDefaultAsync(fc => fc.UserProfileId == userId && fc.CoinId == coinId);

            if (favorite == null)
                return false;

            _context.FavoriteCoins.Remove(favorite);
            await _context.SaveChangesAsync();
            return true;
        }

        // Отримати список улюблених монет користувача
        public async Task<List<Coin>> GetFavoriteCoinsAsync(int userId)
        {
            return await _context.FavoriteCoins
                .Where(fc => fc.UserProfileId == userId)
                .Select(fc => fc.Coin)
                .Include(c => c.Country)
                .Include(c => c.Metal)
                .Include(c => c.Currency)
                .ToListAsync();
        }
    }
}
