import os
import time
import torch
import torchvision
import torch.nn as nn
import torch.optim as optim
from torchvision import transforms, models
from torch.utils.data import Dataset, DataLoader
from PIL import Image
import pandas as pd
from sklearn.model_selection import train_test_split
from sklearn.preprocessing import LabelEncoder
from sklearn.metrics import classification_report, f1_score
import re
from imblearn.over_sampling import RandomOverSampler

CSV_PATH = "MintIQ/Parsed/past_sales.csv"
IMG_ROOT = "MintIQ/Parsed"
ONNX_PATH = "MintIQ/ML_Models/image_evaluation_model.onnx"
device = torch.device("cuda" if torch.cuda.is_available() else "cpu")

def clean_grade(g):
    if not isinstance(g, str):
        return None
    g = re.sub(r"\s*\(.*?\)", "", g).replace(")", "").strip()
    return g if g else None

class CoinDataset(Dataset):
    def __init__(self, dataframe, transform=None):
        self.df = dataframe.reset_index(drop=True)
        self.transform = transform

    def __len__(self):
        return len(self.df)

    def __getitem__(self, idx):
        row = self.df.iloc[idx]
        obv_path = os.path.join(IMG_ROOT, row["Country"], row["CoinName"], "images", row["ObverseImage"])
        rev_path = os.path.join(IMG_ROOT, row["Country"], row["CoinName"], "images", row["ReverseImage"])
        obv = Image.open(obv_path).convert("RGB")
        rev = Image.open(rev_path).convert("RGB")
        combined = Image.new("RGB", (obv.width + rev.width, obv.height))
        combined.paste(obv, (0, 0))
        combined.paste(rev, (obv.width, 0))
        if self.transform:
            combined = self.transform(combined)
        return combined, row["Grade"]

df = pd.read_csv(CSV_PATH)
df["Grade"] = df["Grade"].apply(clean_grade)
df = df[df["Grade"].notna()]
le = LabelEncoder()
df["GradeEncoded"] = le.fit_transform(df["Grade"])

ros = RandomOverSampler(random_state=42)
X = df.drop(columns=["GradeEncoded"])
y = df["GradeEncoded"]
X_resampled, y_resampled = ros.fit_resample(X, y)
X_resampled["GradeEncoded"] = y_resampled
df_oversampled = X_resampled

train_df, val_df = train_test_split(df_oversampled, test_size=0.2, stratify=df_oversampled["GradeEncoded"], random_state=42)

transform_train = transforms.Compose([
    transforms.Resize((224, 448)),
    transforms.RandomApply([
        transforms.ColorJitter(0.2, 0.2, 0.2),
        transforms.RandomAffine(degrees=10, translate=(0.05, 0.05))
    ], p=0.7),
    transforms.RandomHorizontalFlip(),
    transforms.ToTensor()
])
transform_val = transforms.Compose([
    transforms.Resize((224, 448)),
    transforms.ToTensor()
])

train_dataset = CoinDataset(train_df, transform=transform_train)
val_dataset = CoinDataset(val_df, transform=transform_val)
train_loader = DataLoader(train_dataset, batch_size=32, shuffle=True, num_workers=2)
val_loader = DataLoader(val_dataset, batch_size=32, num_workers=2)

model = models.mobilenet_v3_small(weights=models.MobileNet_V3_Small_Weights.DEFAULT)
model.classifier[3] = nn.Linear(model.classifier[3].in_features, len(le.classes_))
model = model.to(device)

criterion = nn.CrossEntropyLoss()
optimizer = torch.optim.SGD(model.parameters(), lr=0.01, momentum=0.9)
scaler = torch.cuda.amp.GradScaler() if torch.cuda.is_available() else None
EPOCHS = 12
PATIENCE = 3
best_f1 = 0
no_improve = 0

if __name__ == '__main__':
    for epoch in range(EPOCHS):
        model.train()
        total_loss = 0
        epoch_start = time.time()
        print(f"\n=== Epoch {epoch+1} started ===")

        for i, (inputs, labels) in enumerate(train_loader):
            batch_start = time.time()
            inputs = inputs.to(device)
            labels = torch.tensor(le.transform(labels), dtype=torch.long).to(device)

            optimizer.zero_grad()
            if scaler:
                with torch.cuda.amp.autocast():
                    outputs = model(inputs)
                    loss = criterion(outputs, labels)
                scaler.scale(loss).backward()
                scaler.step(optimizer)
                scaler.update()
            else:
                outputs = model(inputs)
                loss = criterion(outputs, labels)
                loss.backward()
                optimizer.step()

            total_loss += loss.item()
            print(f"Batch {i+1}/{len(train_loader)} — {time.time() - batch_start:.2f}s")

        print(f"Epoch {epoch+1}, Loss: {total_loss:.4f} — Time: {time.time() - epoch_start:.2f}s")

        # === Оцінка ===
        model.eval()
        all_preds, all_labels = [], []
        with torch.no_grad():
            for inputs, labels in val_loader:
                inputs = inputs.to(device)
                labels_tensor = torch.tensor(le.transform(labels), dtype=torch.long).to(device)
                outputs = model(inputs)
                _, preds = torch.max(outputs, 1)
                all_preds.extend(preds.cpu().numpy())
                all_labels.extend(labels_tensor.cpu().numpy())

        f1 = f1_score(all_labels, all_preds, average='macro')
        print(f"Validation macro F1-score: {f1:.4f}")

        if f1 > best_f1:
            best_f1 = f1
            no_improve = 0
            print("✅ New best model found")
            torch.save(model.state_dict(), "best_model.pth")
        else:
            no_improve += 1
            print(f"⏳ No improvement for {no_improve} epochs")

        if no_improve >= PATIENCE:
            print("⛔ Early stopping triggered")
            break

    print("\n=== Final Evaluation ===")
    print(classification_report(all_labels, all_preds, target_names=le.classes_))

    os.makedirs(os.path.dirname(ONNX_PATH), exist_ok=True)
    dummy_input = torch.randn(1, 3, 224, 448).to(device)
    torch.onnx.export(model, dummy_input, ONNX_PATH,
                      input_names=["input"],
                      output_names=["quality"],
                      opset_version=11)
    print(f"Model saved to {ONNX_PATH}")
