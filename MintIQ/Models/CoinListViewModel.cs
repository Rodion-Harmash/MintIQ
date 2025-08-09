using System.Collections.Generic;

namespace MintIQ.Models
{
    public class CoinListViewModel
    {
        public List<Coin> Coins { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }
}
