import sys
import os
import argparse
import json
import onnxruntime as ort
import numpy as np
import torch
from PIL import Image
from torchvision import transforms

CLASS_LABELS = ['AU', 'F', 'UNC', 'VF', 'XF']

def load_image(image_path):
    transform = transforms.Compose([
        transforms.Resize((224, 448)),
        transforms.ToTensor(),
    ])
    image = Image.open(image_path).convert("RGB")
    tensor = transform(image).unsqueeze(0)
    return tensor.numpy().astype(np.float32)

def predict(image_path, model_path):
    session = ort.InferenceSession(model_path, providers=['CPUExecutionProvider'])
    input_name = session.get_inputs()[0].name
    output_name = session.get_outputs()[0].name

    input_data = load_image(image_path)
    output = session.run([output_name], {input_name: input_data})[0]
    probs = torch.softmax(torch.from_numpy(output[0]), dim=0).numpy()
    pred_index = int(np.argmax(probs))
    pred_class = CLASS_LABELS[pred_index]

    return pred_class, probs

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--image", required=True, help="Path to input image")
    parser.add_argument("--output", required=True, help="Path to output JSON")
    args = parser.parse_args()

    model_path = os.path.join(os.path.dirname(__file__), "..", "ML_Models", "image_evaluation_model.onnx")
    image_path = args.image
    output_path = args.output

    try:
        quality, probs = predict(image_path, model_path)
        result = {
            "quality": quality,
            "probabilities": {cls: round(float(prob), 4) for cls, prob in zip(CLASS_LABELS, probs)}
        }
        with open(output_path, "w", encoding="utf-8") as f:
            json.dump(result, f, ensure_ascii=False, indent=2)
    except Exception as e:
        print(f"Помилка: {e}", file=sys.stderr)
        sys.exit(1)
