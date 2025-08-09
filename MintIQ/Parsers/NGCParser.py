import os
import csv
import requests
from bs4 import BeautifulSoup
from urllib.parse import urljoin
from PIL import Image
from io import BytesIO
import re
import time

BASE_URL = "https://en.numista.com"
HEADERS = {"User-Agent": "Mozilla/5.0"}
CSV_PATH = os.path.join("Parsed", "past_sales.csv")

def clean(text):
    return re.sub(r"[\\/*?\"<>|:]", "_", text.strip().replace(" ", "_"))

def get_coin_info(coin_id):
    try:
        url = f"{BASE_URL}/catalogue/pieces{coin_id}.html"
        res = requests.get(url, headers=HEADERS)
        soup = BeautifulSoup(res.content, "html.parser")
        title = soup.find("h1").text.strip()
        breadcrumb = soup.select("nav#main_breadcrumb a")
        country = breadcrumb[2].text.strip() if len(breadcrumb) > 2 else "UnknownCountry"
        return clean(country), clean(title)
    except:
        return "UnknownCountry", f"coin_{coin_id}"

def strip_grade(text):
    return re.sub(r"\s*\(.*?\)", "", text.strip()).replace("()", "").strip() or "n/a"

def extract_year(text):
    match = re.search(r"\b(1[5-9]\d{2}|20[0-2]\d|2030)\b", text)
    return match.group(1) if match else "n/a"

def split_image(data, save_dir, idx):
    try:
        img = Image.open(BytesIO(data))
        w, h = img.size
        half = w // 2
        obv = img.crop((0, 0, half, h))
        rev = img.crop((half, 0, w, h))
        obv_path = os.path.join(save_dir, f"{idx}_obverse.jpg")
        rev_path = os.path.join(save_dir, f"{idx}_reverse.jpg")
        obv.save(obv_path)
        rev.save(rev_path)
        return os.path.basename(obv_path), os.path.basename(rev_path)
    except:
        return None, None

def parse_coin_sales(coin_id):
    country, title = get_coin_info(coin_id)
    temp_images = []

    sales_url = f"{BASE_URL}/catalogue/past_sales.php?id={coin_id}"
    try:
        res = requests.get(sales_url, headers=HEADERS)
        soup = BeautifulSoup(res.content, "html.parser")
        table = soup.find("table")
        if not table:
            return []
    except:
        return []

    rows = table.find_all("tr")[1:]
    result = []
    idx = 0

    for row in rows:
        cols = row.find_all("td")
        if len(cols) < 6:
            continue

        year = extract_year(cols[2].text.strip())
        grade = strip_grade(cols[4].text.strip())
        img_tags = cols[0].find_all("img")
        if not img_tags:
            continue

        for img_tag in img_tags:
            try:
                img_url = urljoin(BASE_URL, img_tag["src"].replace("-mini", ""))
                img_data = requests.get(img_url, headers=HEADERS).content

                temp_dir = os.path.join("Parsed", country, title, "images")
                os.makedirs(temp_dir, exist_ok=True)

                obv, rev = split_image(img_data, temp_dir, idx)
                if obv and rev:
                    result.append([coin_id, country, title, year, grade, obv, rev])
                    idx += 1
            except:
                continue

    if not result:
        # якщо немає даних, видаляємо тимчасову папку, якщо вона була
        try:
            full_path = os.path.join("Parsed", country, title)
            if os.path.exists(full_path):
                import shutil
                shutil.rmtree(full_path)
        except:
            pass

    return result

def main():
    os.makedirs("Parsed", exist_ok=True)
    write_header = not os.path.exists(CSV_PATH)

    with open(CSV_PATH, "a", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        if write_header:
            writer.writerow(["CoinID", "Country", "CoinName", "Year", "Grade", "ObverseImage", "ReverseImage"])

        for coin_id in range(10900, 11100):
            try:
                rows = parse_coin_sales(coin_id)
                if rows:
                    writer.writerows(rows)
                time.sleep(1)
            except:
                continue

if __name__ == "__main__":
    main()
