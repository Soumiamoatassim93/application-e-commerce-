import requests
import os

url = "https://huggingface.co/bartowski/TinyLlama-1.1B-Chat-v1.0-GGUF/resolve/main/TinyLlama-1.1B-Chat-v1.0.Q4_K_M.gguf"
output = "models/tinyllama.gguf"

os.makedirs("models", exist_ok=True)

print("Téléchargement en cours...")
response = requests.get(url, stream=True)
total_size = int(response.headers.get('content-length', 0))

with open(output, 'wb') as f:
    downloaded = 0
    for data in response.iter_content(chunk_size=8192):
        downloaded += len(data)
        f.write(data)
        if total_size > 0:
            percent = (downloaded / total_size) * 100
            print(f"\rProgression: {percent:.1f}%", end='')

print(f"\n✅ Téléchargé: {output}")
