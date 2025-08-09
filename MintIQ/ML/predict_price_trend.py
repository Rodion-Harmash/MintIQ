import sys
import os
import json
import pickle
import numpy as np
import pandas as pd

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
CSV_PRICE = os.path.join(SCRIPT_DIR, "..", "Parsed", "ua_coins_price_history.csv")
CSV_META = os.path.join(SCRIPT_DIR, "..", "Parsed", "ua_coins_dataset.csv")
MODEL_PATH = os.path.join(SCRIPT_DIR, "..", "ML_Models", "price_trend_model.pkl")
OUTPUT_DIR = os.path.join(SCRIPT_DIR, "..", "forecast_output")

if len(sys.argv) < 2:
    sys.stderr.write("Не передано coin_id\n")
    sys.exit(1)

coin_id = sys.argv[1]
os.makedirs(OUTPUT_DIR, exist_ok=True)
output_path = os.path.join(OUTPUT_DIR, f"{coin_id}.json")

def write_error(msg):
    with open(output_path, "w", encoding="utf-8") as f:
        json.dump({"error": msg}, f, ensure_ascii=False, indent=2)
    sys.stderr.write(msg + "\n")
    sys.exit(0)

try:
    price_df = pd.read_csv(CSV_PRICE, delimiter=';')
    meta_df = pd.read_csv(CSV_META, delimiter=';')
except Exception as e:
    write_error(f"Помилка читання CSV: {e}")

if coin_id not in price_df['CoinID'].astype(str).values:
    write_error(f"Монета {coin_id} відсутня у файлі історії цін")

price_df = price_df[price_df['CoinID'].astype(str) == coin_id]
meta_row = meta_df[meta_df['CoinID'].astype(str) == coin_id]

if meta_row.empty:
    write_error(f"Немає метаданих для монети {coin_id}")

meta_row = meta_row.iloc[0]

def normalize_metal(metal):
    metal = str(metal).strip().lower()
    if "золото" in metal or "au" in metal:
        return "золото"
    elif "срібло" in metal or "ag" in metal:
        return "срібло"
    return "інше"

metal = normalize_metal(meta_row['Metal'])
metal_onehot = {
    "золото": [1, 0, 0],
    "срібло": [0, 1, 0],
    "інше":   [0, 0, 1]
}[metal]

def parse_num(val):
    return pd.to_numeric(str(val).replace(' ', '').replace(',', '.'), errors='coerce') or 0

meta_features = [
    parse_num(meta_row['Weight']),
    parse_num(meta_row['Diameter']),
    parse_num(meta_row['Nominal']),
    parse_num(meta_row['Mintage']),
    *metal_onehot
]

price_df['Date'] = pd.to_datetime(price_df['Date'], errors='coerce')
price_df = price_df.sort_values('Date')
price_df['Price'] = pd.to_numeric(price_df['Price'], errors='coerce')
price_df = price_df.dropna(subset=['Price'])

prices = price_df['Price'].values
if len(prices) < 100:
    write_error("Недостатньо історичних даних для прогнозу")

if not os.path.exists(MODEL_PATH):
    write_error(f"Модель не знайдена: {MODEL_PATH}")

try:
    with open(MODEL_PATH, "rb") as f:
        model, lags = pickle.load(f)
except Exception as e:
    write_error(f"Помилка завантаження моделі: {e}")

STEP = 7
SENSITIVITY_FACTOR = 0.2
forecast_days = [7, 30, 180, 365]
forecast_steps = {d: d // STEP for d in forecast_days}
max_steps = max(forecast_steps.values())

current_prices = list(prices)
result = {}
previous_forecast = prices[-1]

for step in range(1, max_steps + 1):
    lag_values = [current_prices[-l] if len(current_prices) >= l else 0 for l in lags]
    features = {f'lag_{l}': lag_values[i] for i, l in enumerate(lags)}
    features['price_mean'] = np.mean(lag_values)
    features['price_std'] = np.std(lag_values)
    features['price_delta'] = lag_values[0] - lag_values[1] if len(lag_values) > 1 else 0
    features['price_slope'] = sum([lag_values[j] - lag_values[j + 1] for j in range(len(lag_values) - 1)])

    for i, val in enumerate(meta_features):
        features[f'extra_{i}'] = val

    df_input = pd.DataFrame([features])
    try:
        next_price = model.predict(df_input)[0]
    except Exception as e:
        write_error(f"Помилка прогнозування (крок {step}): {e}")

    delta = next_price - lag_values[0]
    next_price += delta * SENSITIVITY_FACTOR

    current_prices.append(next_price)

    for day, req_step in forecast_steps.items():
        if step == req_step:
            full_delta = next_price - previous_forecast
            percent = (full_delta / previous_forecast) * 100 if previous_forecast else 0
            result[str(day)] = {
                "value": round(next_price, 2),
                "delta": round(full_delta, 2),
                "percent": round(percent, 2)
            }
            previous_forecast = next_price

output = {
    "horizons": result,
    "score": None
}

with open(output_path, "w", encoding="utf-8") as f:
    json.dump(output, f, ensure_ascii=False, indent=2)

print(f"Прогноз збережено: {output_path}")
