import os
import pickle
import pandas as pd
import numpy as np
import lightgbm as lgb
from sklearn.metrics import r2_score

CSV_PRICE = "MintIQ/Parsed/ua_coins_price_history.csv"
CSV_META = "MintIQ/Parsed/ua_coins_dataset.csv"
MODEL_PATH = "MintIQ/ML_Models/price_trend_model.pkl"

price_df = pd.read_csv(CSV_PRICE, delimiter=';')
meta_df = pd.read_csv(CSV_META, delimiter=';')

price_df['Date'] = pd.to_datetime(price_df['Date'], errors='coerce')
price_df['Price'] = pd.to_numeric(price_df['Price'], errors='coerce')
price_df = price_df.dropna(subset=['Date', 'Price'])

def normalize_metal(metal):
    metal = str(metal).lower()
    if "золото" in metal or "au" in metal:
        return "золото"
    elif "срібло" in metal or "ag" in metal:
        return "срібло"
    return "інше"

meta_df['Metal'] = meta_df['Metal'].astype(str).apply(normalize_metal)
meta_df['MetalEncoded'] = meta_df['Metal'].map({
    "золото": [1, 0, 0],
    "срібло": [0, 1, 0],
    "інше": [0, 0, 1]
})
meta_df['Weight'] = pd.to_numeric(meta_df['Weight'], errors='coerce').fillna(0)
meta_df['Diameter'] = pd.to_numeric(meta_df['Diameter'], errors='coerce').fillna(0)
meta_df['Nominal'] = pd.to_numeric(meta_df['Nominal'], errors='coerce').fillna(0)
meta_df['Mintage'] = pd.to_numeric(meta_df['Mintage'], errors='coerce').fillna(0)

STEP = 7
LAGS = [STEP * i for i in range(1, 11)]  # 7, 14, ..., 70

rows = []
for coin_id, group in price_df.groupby("CoinID"):
    group = group.sort_values("Date")
    meta_row = meta_df[meta_df["CoinID"] == coin_id]
    if meta_row.empty or len(group) <= max(LAGS):
        continue

    meta_values = meta_row.iloc[0]
    metal = meta_values['MetalEncoded']
    extra_features = [
        meta_values['Weight'],
        meta_values['Diameter'],
        meta_values['Nominal'],
        meta_values['Mintage'],
        *metal
    ]

    prices = group['Price'].values

    for i in range(max(LAGS), len(prices)):
        sample = {f'lag_{l}': prices[i - l] for l in LAGS}
        last_lags = [prices[i - l] for l in LAGS]
        sample['price_mean'] = np.mean(last_lags)
        sample['price_std'] = np.std(last_lags)
        sample['price_delta'] = last_lags[0] - last_lags[1]
        sample['price_slope'] = sum([last_lags[j] - last_lags[j + 1] for j in range(len(last_lags) - 1)])
        sample['target'] = prices[i]
        for j, val in enumerate(extra_features):
            sample[f'extra_{j}'] = val
        rows.append(sample)

df = pd.DataFrame(rows)
X = df.drop(columns='target')
y = df['target']

model = lgb.LGBMRegressor(n_estimators=100, max_depth=7)
model.fit(X, y)

os.makedirs(os.path.dirname(MODEL_PATH), exist_ok=True)
with open(MODEL_PATH, "wb") as f:
    pickle.dump((model, LAGS), f)

y_pred = model.predict(X)
score = r2_score(y, y_pred)
print(f"R² score: {score:.4f}")
