from fastapi import FastAPI
import uvicorn

app = FastAPI()

@app.get("/")
def root():
    return {"message": "API fonctionne!", "status": "ok"}
@app.get("/health")
def health():
    return {"status": "healthy", "service": "test-api"}

if __name__ == "__main__":
    print("🚀 Démarrage API simple sur port 8000...")
    uvicorn.run(app, host="0.0.0.0", port=8000)
