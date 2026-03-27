"""
API LLM pour application e-commerce .NET
Service FastAPI avec Ollama (LLM local)
"""

from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
from typing import Optional, List, Dict, Any
import logging
from datetime import datetime
import requests
import os

# ======================================================
# CONFIGURATION LOGGING
# ======================================================
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

# ======================================================
# CONFIGURATION OLLAMA
# ======================================================
OLLAMA_URL = "http://localhost:11434/api/generate"
OLLAMA_TAGS_URL = "http://localhost:11434/api/tags"
OLLAMA_MODEL = "mistral"

def ollama_available() -> bool:
    try:
        r = requests.get(OLLAMA_TAGS_URL, timeout=2)
        return r.status_code == 200
    except:
        return False

OLLAMA_ENABLED = ollama_available()

if OLLAMA_ENABLED:
    logger.info(f"✅ Ollama détecté (modèle: {OLLAMA_MODEL})")
else:
    logger.warning("⚠️ Ollama indisponible → mode simulation activé")

def generate_with_ollama(prompt: str, max_tokens=200, temperature=0.7) -> str:
    payload = {
        "model": OLLAMA_MODEL,
        "prompt": prompt,
        "stream": False,
        "options": {
            "temperature": temperature,
            "num_predict": max_tokens
        }
    }
    response = requests.post(OLLAMA_URL, json=payload, timeout=60)
    response.raise_for_status()
    return response.json()["response"].strip()

# ======================================================
# FASTAPI INIT
# ======================================================
app = FastAPI(
    title="LLM E-commerce API",
    description="API LLM pour application e-commerce .NET",
    version="1.0.0"
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# ======================================================
# MODELES Pydantic
# ======================================================
class ChatRequest(BaseModel):
    prompt: str
    max_tokens: Optional[int] = 200
    temperature: Optional[float] = 0.7
    context: Optional[str] = None

class CustomerSupportRequest(BaseModel):
    user_message: str
    order_id: Optional[str] = None
    customer_name: Optional[str] = None
    language: str = "fr"

class ProductDescriptionRequest(BaseModel):
    product_name: str
    brand: str
    features: List[str]
    target_audience: Optional[str] = "general"
    tone: Optional[str] = "professional"

# ======================================================
# PROMPTS
# ======================================================
SYSTEM_PROMPT = """Tu es TechBot, assistant d'un site e-commerce informatique.

Règles STRICTES :
1. Tu parles UNIQUEMENT de produits informatiques
2. Marques autorisées : Dell, HP, ASUS, Lenovo, MSI
3. Mentionne des prix approximatifs
4. Réponses courtes (2-3 phrases)
"""

SUPPORT_PROMPT = """Tu es un agent de support client e-commerce.
Sois professionnel, empathique et clair.

Contexte: {context}
Message client: {message}
Langue: {language}

Réponse:"""

DESCRIPTION_PROMPT = """Génère une description produit e-commerce SEO.

Produit: {product}
Marque: {brand}
Caractéristiques:
{features}

Public cible: {audience}
Ton: {tone}

Description:"""

REVIEW_PROMPT = """Analyse cet avis client:

Avis: {review}

Donne:
1. Sentiment
2. Score /10
3. Points forts
4. Points faibles
"""

# ======================================================
# ROUTES
# ======================================================
@app.get("/")
async def root():
    return {
        "service": "LLM E-commerce API",
        "status": "running",
        "model": OLLAMA_MODEL if OLLAMA_ENABLED else "simulation",
        "timestamp": datetime.now().isoformat()
    }

@app.get("/health")
async def health():
    return {
        "status": "healthy",
        "ollama_available": OLLAMA_ENABLED,
        "timestamp": datetime.now().isoformat()
    }

# ------------------------------------------------------
@app.post("/api/chat/generate")
async def chat_generate(request: ChatRequest):
    try:
        full_prompt = SYSTEM_PROMPT + "\n"
        if request.context:
            full_prompt += f"Contexte: {request.context}\n"
        full_prompt += f"Question: {request.prompt}\nRéponse:"

        if OLLAMA_ENABLED:
            response = generate_with_ollama(
                full_prompt,
                request.max_tokens,
                request.temperature
            )
        else:
            response = "Je peux vous aider sur nos PC Dell, ASUS ou HP. Consultez notre catalogue en ligne."

        return {
            "success": True,
            "response": response,
            "model_used": OLLAMA_MODEL if OLLAMA_ENABLED else "simulation"
        }
    except Exception as e:
        logger.error(e)
        raise HTTPException(status_code=500, detail=str(e))

# ------------------------------------------------------
@app.post("/api/support/assist")
async def support_assist(request: CustomerSupportRequest):
    context = []
    if request.order_id:
        context.append(f"Commande {request.order_id}")
    if request.customer_name:
        context.append(f"Client {request.customer_name}")

    prompt = SUPPORT_PROMPT.format(
        context=" | ".join(context) if context else "Client sans historique",
        message=request.user_message,
        language=request.language
    )

    if OLLAMA_ENABLED:
        response = generate_with_ollama(prompt, 200, 0.7)
    else:
        response = "Merci pour votre message. Un conseiller vous contactera rapidement."

    return {
        "success": True,
        "response": response
    }

# ------------------------------------------------------
@app.post("/api/content/description")
async def product_description(request: ProductDescriptionRequest):
    features = "\n- " + "\n- ".join(request.features)

    prompt = DESCRIPTION_PROMPT.format(
        product=request.product_name,
        brand=request.brand,
        features=features,
        audience=request.target_audience,
        tone=request.tone
    )

    if OLLAMA_ENABLED:
        description = generate_with_ollama(prompt, 300, 0.8)
    else:
        description = f"{request.product_name} de {request.brand}, idéal pour {request.target_audience}."

    return {
        "success": True,
        "description": description
    }

# ------------------------------------------------------
@app.post("/api/analytics/review")
async def analyze_review(review_text: str):
    prompt = REVIEW_PROMPT.format(review=review_text)

    if OLLAMA_ENABLED:
        analysis = generate_with_ollama(prompt, 200, 0.3)
    else:
        analysis = "Sentiment neutre. Avis standard."

    return {
        "success": True,
        "analysis": analysis
    }

# ======================================================
# MIDDLEWARE LOG
# ======================================================
@app.middleware("http")
async def log_requests(request, call_next):
    start = datetime.now()
    response = await call_next(request)
    duration = (datetime.now() - start).total_seconds()
    logger.info(f"{request.method} {request.url.path} -> {response.status_code} ({duration:.2f}s)")
    return response

# ======================================================
# MAIN
# ======================================================
if __name__ == "__main__":
    import uvicorn

    logger.info("🚀 Démarrage API LLM E-commerce")
    uvicorn.run(
        "api:app",
        host="0.0.0.0",
        port=8000,
        reload=True
    )
