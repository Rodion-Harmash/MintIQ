using System.ComponentModel.DataAnnotations;

namespace MintIQ.Models
{
    public class Metal
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public bool IsPrecious { get; set; }

        public ICollection<Coin> Coins { get; set; }
    }
}
