using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MintIQ.Models;

namespace MintIQ.Services
{
    public class AuctionLotService
    {
        private readonly string _csvPath = Path.Combine("Parsed", "auction_lots.csv");

        public List<AuctionLot> GetAuctionLots()
        {
            var lots = new List<AuctionLot>();

            if (!File.Exists(_csvPath))
                return lots;

            var lines = File.ReadAllLines(_csvPath).Skip(1); // Пропускаємо заголовок
            foreach (var line in lines)
            {
                var parts = line.Split(',');

                if (parts.Length < 7)
                    continue;

                var lot = new AuctionLot
                {
                    AuctionLotID = int.Parse(parts[0]),
                    CoinID = parts[1] != "n/a" ? int.Parse(parts[1]) : (int?)null,
                    StartPrice = decimal.TryParse(parts[2], out var sp) ? sp : 0,
                    FinalPrice = decimal.TryParse(parts[3], out var fp) ? fp : 0,
                    EndDate = DateTime.TryParse(parts[4], out var ed) ? ed : (DateTime?)null,
                    Status = parts[5],
                    AuctionUrl = parts[6]
                };

                lots.Add(lot);
            }

            return lots;
        }
    }
}
