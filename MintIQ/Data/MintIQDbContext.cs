using Microsoft.EntityFrameworkCore;
using MintIQ.Models;

namespace MintIQ.Data
{
    public class MintIQDbContext : DbContext
    {
        public MintIQDbContext(DbContextOptions<MintIQDbContext> options) : base(options) { }

        public DbSet<Coin> Coins { get; set; }
        public DbSet<CoinPrice> CoinPrices { get; set; }
        public DbSet<PriceHistory> PriceHistories { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<Metal> Metals { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<FavoriteCoin> FavoriteCoins { get; set; }
        public DbSet<Recommendation> Recommendations { get; set; }
        public DbSet<ViewHistory> ViewHistories { get; set; }
        public DbSet<ImageEvaluationResult> ImageEvaluationResults { get; set; }
        public DbSet<AuctionLot> AuctionLots { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // FavoriteCoins — many-to-many composite key
            modelBuilder.Entity<FavoriteCoin>()
                .HasKey(fc => new { fc.UserProfileId, fc.CoinId });

            modelBuilder.Entity<FavoriteCoin>()
                .HasOne(fc => fc.UserProfile)
                .WithMany(u => u.FavoriteCoins)
                .HasForeignKey(fc => fc.UserProfileId);

            modelBuilder.Entity<FavoriteCoin>()
                .HasOne(fc => fc.Coin)
                .WithMany()
                .HasForeignKey(fc => fc.CoinId);

            // Coin: номінал, вага, діаметр — залишаємо decimal, але precision 18,2
            modelBuilder.Entity<Coin>()
                .Property(c => c.Nominal)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Coin>()
                .Property(c => c.Weight)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Coin>()
                .Property(c => c.Diameter)
                .HasPrecision(18, 2);

            // Додаємо bigint для Mintage
            modelBuilder.Entity<Coin>()
                .Property(c => c.Mintage)
                .HasColumnType("bigint");

            // Ціни — залишаємо decimal, але з більшою точністю
            modelBuilder.Entity<CoinPrice>()
                .Property(p => p.Price)
                .HasPrecision(18, 2);

            modelBuilder.Entity<PriceHistory>()
                .Property(p => p.Price)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ImageEvaluationResult>()
                .Property(e => e.EstimatedPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<AuctionLot>()
                .Property(a => a.Price)
                .HasPrecision(18, 2);
        }

    }
}
