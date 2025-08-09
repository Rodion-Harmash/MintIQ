using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class Country
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public bool IsHistorical { get; set; }

        public ICollection<Currency> Currencies { get; set; }
        public ICollection<Coin> Coins { get; set; }
    }
}
