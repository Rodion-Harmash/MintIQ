import csv
from decimal import Decimal
import os

# абсолютний шлях до цього скрипта
base_path = os.path.dirname(os.path.abspath(__file__))
csv_path = os.path.join(base_path, "ua_coins_dataset.csv")

max_price = Decimal('-Infinity')
max_row = None
rows = []

# Зчитування та очищення
with open(csv_path, encoding="utf-8") as f:
    reader = csv.DictReader(f, delimiter=';')
    fieldnames = reader.fieldnames
    for row in reader:
        mintage_raw = row["Mintage"]
        mintage_clean = mintage_raw.replace(' ', '').replace('\u00A0', '')  # також прибираємо non-breaking space
        if mintage_clean.strip().isdigit():
            row["Mintage"] = mintage_clean
            price = Decimal(mintage_clean)
            if price > max_price:
                max_price = price
                max_row = row
        else:
            row["Mintage"] = ""  # якщо не число — очищаємо
        rows.append(row)

# Перезапис CSV з очищеним тиражем
with open(csv_path, mode="w", encoding="utf-8", newline="") as f:
    writer = csv.DictWriter(f, fieldnames=fieldnames, delimiter=';')
    writer.writeheader()
    writer.writerows(rows)

# Вивід результату
print("Найбільший тираж:", max_price)
print("Рядок:", max_row)
