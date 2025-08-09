using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class Currency
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }
        [Required]
        public string Code { get; set; }
        public string Symbol { get; set; }

        public int CountryId { get; set; }
        public Country Country { get; set; }

        public ICollection<Coin> Coins { get; set; }
        public ICollection<CoinPrice> CoinPrices { get; set; }
    }
}
