import os
import requests
import csv
from datetime import datetime, timedelta
import time

# Налаштування
start_date = datetime(2015, 1, 1)
end_date = datetime(2025, 5, 8)
output_dir = os.path.join("MintIQ", "Parsed")
output_path = os.path.join(output_dir, "nbu_exchange_rates.csv")
os.makedirs(output_dir, exist_ok=True)

# Запис у CSV
with open(output_path, "w", newline="", encoding="utf-8") as f:
    writer = csv.writer(f, delimiter=';')
    writer.writerow(["Date", "USD", "EUR"])

    current_date = start_date
    while current_date <= end_date:
        date_str = current_date.strftime("%Y%m%d")
        formatted_date = current_date.strftime("%Y-%m-%d")
        url = f"https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange?date={date_str}&json"

        success = False
        for attempt in range(3):
            try:
                res = requests.get(url, timeout=5)
                res.raise_for_status()
                data = res.json()

                usd = next((x["rate"] for x in data if x["cc"] == "USD"), None)
                eur = next((x["rate"] for x in data if x["cc"] == "EUR"), None)

                if usd and eur:
                    writer.writerow([formatted_date, round(usd, 4), round(eur, 4)])
                    f.flush()
                    print(f"✅ {formatted_date} — USD: {usd}, EUR: {eur}")
                else:
                    print(f"⚠️ {formatted_date}: Курси не знайдено")
                success = True
                break  # Вихід із циклу спроб
            except Exception as e:
                print(f"❌ Спроба {attempt + 1} — {formatted_date}: {e}")
                time.sleep(1)  # Коротка затримка перед новою спробою

        if not success:
            print(f"⛔ Пропущено: {formatted_date}")

        current_date += timedelta(days=1)

print(f"\n🔚 Готово. CSV збережено в {output_path}")
