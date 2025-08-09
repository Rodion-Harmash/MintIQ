using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MintIQ.Models
{
    public class Coin
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public int CountryId { get; set; }

        [Required]
        public int MetalId { get; set; }

        [Required]
        public int CurrencyId { get; set; }

        public decimal Weight { get; set; }
        public decimal Diameter { get; set; }

        [Required]
        [Column(TypeName = "bigint")]
        public decimal Nominal { get; set; }

        [Required]
        public string ImageFolder { get; set; }

        [Required]
        [Column(TypeName = "bigint")]
        public int Mintage { get; set; } 

        public Country Country { get; set; }
        public Metal Metal { get; set; }
        public Currency Currency { get; set; }

        public ICollection<CoinPrice> Prices { get; set; }
        public ICollection<PriceHistory> PriceHistory { get; set; }

        [NotMapped]
        public string ObverseImagePath => $"/images/coins/{ImageFolder}/obverse.jpg";

        [NotMapped]
        public string ReverseImagePath => $"/images/coins/{ImageFolder}/reverse.jpg";
    }
}
