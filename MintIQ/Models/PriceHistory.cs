using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MintIQ.Models
{
    public class PriceHistory
    {
        [Column(TypeName = "bigint")]
        public int Id { get; set; }

        [Required]
        public int CoinId { get; set; }

        public Coin Coin { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public int CurrencyId { get; set; }

        public Currency Currency { get; set; }

        [Required]
        public DateTime DateRecorded { get; set; }
    }
}
