import os
import csv

CSV_PATH = os.path.join("Parsed", "auction_lots.csv")
os.makedirs("Parsed", exist_ok=True)

def generate_dummy_auction_lots():
    dummy_data = [
        [1, 2503, 4000, 4500, "2025-04-30", "Продано", "https://violity.com/ua/lot1"],
        [2, 2505, 3000, 0, "2025-04-29", "Не продано", "https://violity.com/ua/lot2"],
        [3, 2508, 1500, 1700, "2025-04-28", "Продано", "https://violity.com/ua/lot3"],
        [4, 2512, 800, 900, "2025-04-27", "Продано", "https://violity.com/ua/lot4"]
    ]

    with open(CSV_PATH, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow(["AuctionLotID", "CoinID", "StartPrice", "FinalPrice", "EndDate", "Status", "AuctionUrl"])
        writer.writerows(dummy_data)

    print(f"Заглушкові аукціонні лоти збережені у {CSV_PATH}")

if __name__ == "__main__":
    generate_dummy_auction_lots()
