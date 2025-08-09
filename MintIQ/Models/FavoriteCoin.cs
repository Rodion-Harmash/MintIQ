namespace MintIQ.Models
{
    public class FavoriteCoin
    {
        public int UserProfileId { get; set; }
        public UserProfile UserProfile { get; set; }

        public int CoinId { get; set; }
        public Coin Coin { get; set; }
    }
}
