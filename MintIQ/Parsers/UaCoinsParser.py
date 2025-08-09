import os
import csv
import requests
from bs4 import BeautifulSoup
from urllib.parse import urljoin
import re

BASE_URL = "https://www.ua-coins.info"
HEADERS = {"User-Agent": "Mozilla/5.0"}

BASE_DIR = os.path.join("MintIQ", "Parsed")
IMG_DIR_BASE = os.path.join(BASE_DIR, "UaCoins", "Ukraine")
CSV_META = os.path.join(BASE_DIR, "ua_coins_dataset.csv")
CSV_PRICE = os.path.join(BASE_DIR, "ua_coins_price_history.csv")

os.makedirs(IMG_DIR_BASE, exist_ok=True)
os.makedirs(BASE_DIR, exist_ok=True)

def clean(text):
    return re.sub(r"[\\/*?\"<>|:]", "_", text.strip())

def simplify_name(full_name):
    name = full_name.split(',')[0].strip()
    match = re.search(r"Монета\s(.*?)\s\d+\s?грн", name)
    base = match.group(1).strip() if match else name.replace("Монета", "").strip()
    # Закрити дужку, якщо одна незакрита
    if base.count('(') > base.count(')'):
        base += ')'
    return base

def normalize_metal(text):
    t = text.lower()
    if 'ag' in t or 'срібло' in t:
        return "срібло"
    if 'au' in t or 'золото' in t:
        return "золото"
    return text.strip()

def extract_year(date_text):
    match = re.search(r"\b(1[5-9]\d{2}|20[0-2]\d|2030)\b", date_text)
    return match.group(1) if match else date_text[:4]

def save_image(relative_path, save_path):
    url = urljoin(BASE_URL, relative_path)
    try:
        img_data = requests.get(url, headers=HEADERS).content
        with open(save_path, "wb") as f:
            f.write(img_data)
    except:
        pass

def parse_js_price_history(soup, coin_id):
    script_tags = soup.find_all("script")
    js_data_pattern = re.compile(r'data\.addRows\(\[(.*?)\]\);', re.DOTALL)

    for script in script_tags:
        if script.string and 'data.addRows' in script.string:
            matches = js_data_pattern.findall(script.string)
            if matches:
                raw_data = matches[0]
                data_rows = re.findall(r'new Date\((\d+), (\d+), (\d+)\), (\d+)', raw_data)
                result = []
                for year, month, day, price in data_rows:
                    date = f"{year}-{str(int(month)+1).zfill(2)}-{day.zfill(2)}"
                    result.append([coin_id, date, float(price), "грн"])
                return result
    return []

def parse_coin(coin_id):
    url = f"{BASE_URL}/ua/list/{coin_id}"
    res = requests.get(url, headers=HEADERS)

    if res.status_code != 200:
        return

    soup = BeautifulSoup(res.content, "html.parser")

    title_tag = soup.find("h1")
    raw_name = title_tag.text.strip() if title_tag else "Unknown"
    name = clean(simplify_name(raw_name))

    table = soup.select_one("table.coin-info")
    value_row = table.select("tr")[1] if table else None
    cells = value_row.find_all("td") if value_row else []

    year_val = extract_year(cells[0].text.strip()) if len(cells) > 0 else "n/a"
    nominal = cells[1].text.strip() if len(cells) > 1 else "n/a"
    metal_raw = cells[2].text.strip() if len(cells) > 2 else "n/a"
    metal = normalize_metal(metal_raw)
    weight = cells[3].text.strip() if len(cells) > 3 else "n/a"
    diameter = cells[4].text.strip() if len(cells) > 4 else "n/a"
    mintage = cells[5].text.strip().replace("шт.", "").strip() if len(cells) > 5 else "n/a"

    currency_meta = "карбованець" if coin_id <= 12 else "гривня"
    country = "Україна"

    IMG_DIR = os.path.join(IMG_DIR_BASE, str(coin_id))
    os.makedirs(IMG_DIR, exist_ok=True)

    obv_rel = f"/images/coins/big/{coin_id}_obverse.png"
    rev_rel = f"/images/coins/big/{coin_id}_reverse.png"

    obv_path = os.path.join(IMG_DIR, f"{coin_id}_obverse.jpg")
    rev_path = os.path.join(IMG_DIR, f"{coin_id}_reverse.jpg")

    save_image(obv_rel, obv_path)
    save_image(rev_rel, rev_path)

    with open(CSV_META, "a", newline="", encoding="utf-8") as f1:
        writer = csv.writer(f1, delimiter=';')
        if f1.tell() == 0:
            writer.writerow(["CoinID", "Name", "Country", "Year", "Metal", "Weight", "Diameter", "Nominal", "Currency", "Mintage", "ObverseImage", "ReverseImage"])
        writer.writerow([coin_id, name, country, year_val, metal, weight, diameter, nominal, currency_meta, mintage,
                         f"{coin_id}_obverse.jpg", f"{coin_id}_reverse.jpg"])

    history_rows = parse_js_price_history(soup, coin_id)

    with open(CSV_PRICE, "a", newline="", encoding="utf-8") as f2:
        writer = csv.writer(f2, delimiter=';')
        if f2.tell() == 0:
            writer.writerow(["CoinID", "Date", "Price", "Currency"])
        writer.writerows(history_rows)

if __name__ == "__main__":
    for coin_id in range(1, 3001):
        parse_coin(coin_id)
