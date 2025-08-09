using System.ComponentModel.DataAnnotations;
using CsvHelper.Configuration.Attributes;

namespace MintIQ.Models
{
    public class PastSalesEntry
    {
        [Ignore]
        public int Id { get; set; } = 0;

        [Name("CoinID")]
        public int CoinId { get; set; }

        [Name("Country")]
        public string Country { get; set; }

        [Name("CoinName")]
        public string CoinName { get; set; }

        [Name("Year")]
        public int Year { get; set; }

        [Name("Grade")]
        public string Grade { get; set; }

        [Name("ObverseImage")]
        public string ObverseImage { get; set; }

        [Name("ReverseImage")]
        public string ReverseImage { get; set; }
    }
}
