namespace MintIQ.Models
{
    public class AuctionLot
    {
        public int AuctionLotID { get; set; }
        public int? CoinID { get; set; }
        public int Price { get; set; }
        public decimal StartPrice { get; set; }
        public decimal FinalPrice { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; }
        public string AuctionUrl { get; set; }
    }
}
