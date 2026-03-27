"""
API LLM pour application e-commerce .NET
Service FastAPI avec Llama.cpp
"""

from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
from typing import Optional, List, Dict, Any
import logging
from datetime import datetime
import json

# Configuration du logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(
    title="LLM E-commerce API",
    description="API d'agent LLM pour application e-commerce .NET",
    version="1.0.0"
)

# Configuration CORS pour permettre les requêtes depuis votre .NET
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # En prod, spécifiez votre domaine .NET
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Modèles de données Pydantic
class ChatRequest(BaseModel):
    """Requête pour la génération de texte"""
    prompt: str
    max_tokens: Optional[int] = 200
    temperature: Optional[float] = 0.7
    context: Optional[str] = None  # Contexte supplémentaire (historique, infos produit, etc.)

class ProductInfo(BaseModel):
    """Informations produit pour le contexte"""
    product_id: str
    name: str
    category: str
    price: float
    attributes: Optional[Dict[str, Any]] = None

class CustomerSupportRequest(BaseModel):
    """Requête pour le support client"""
    user_message: str
    order_id: Optional[str] = None
    customer_name: Optional[str] = None
    language: str = "fr"

class ProductDescriptionRequest(BaseModel):
    """Requête pour générer des descriptions produit"""
    product_name: str
    brand: str
    features: List[str]
    target_audience: Optional[str] = "general"
    tone: Optional[str] = "professional"  # professional, friendly, enthusiastic

# ========== SECTION MODÈLE LLAMA ==========
try:
    from llama_cpp import Llama
    
    # Chemin vers VOTRE modèle téléchargé
    MODEL_PATH = "./models/phi-3-mini.gguf"
    
    llm = Llama(
        model_path=MODEL_PATH,
        n_ctx=1024,      # Taille du contexte
        n_threads=4,     # Nombre de threads CPU
        n_gpu_layers=0,  # Couches GPU (0 = CPU only)
        verbose=False
    )
    logger.info(f"✅ Modèle Llama chargé depuis {MODEL_PATH}")
    
except ImportError:
    logger.warning("⚠️ llama-cpp-python non installé. Mode simulation activé.")
    llm = None
except Exception as e:
    logger.error(f"❌ Erreur chargement modèle: {e}")
    llm = None

# Templates de prompts pour e-commerce
PROMPT_TEMPLATES = {
    "customer_support": """Tu es un assistant client expert pour un site e-commerce d'informatique.

Règles importantes :
1. Sois professionnel, empathique et utile
2. Recommande des produits pertinents
3. Guide vers les procédures appropriées
4. Pour les problèmes complexes, propose de contacter le support humain
5. Reste concis et clair

Contexte: {context}
Message du client: {user_message}
Langue: {language}

Réponse de l'assistant:""",
    
    "product_recommendation": """Tu es un conseiller shopping expert en informatique.

Historique d'achats: {purchase_history}
Produits consultés: {viewed_products}

Recommande 3 produits maximum avec:
- Nom du produit
- Prix approximatif
- Pourquoi il convient
- Un avantage unique

Sois persuasif mais honnête. Ne crée pas de fausses promotions.

Recommandations:""",
    
    "product_description": """Génère une description produit attractive pour un site e-commerce.

Produit: {product_name}
Marque: {brand}
Caractéristiques: {features}
Public cible: {target_audience}
Ton: {tone}

La description doit:
1. Être convaincante et mettre en valeur les bénéfices
2. Être optimisée SEO avec mots-clés naturels
3. Être claire et concise (100-150 mots)
4. Inclure un appel à l'action

Description:""",
    
    "review_analysis": """Analyse cet avis client pour un site e-commerce:

Avis: {review_text}

Extrais:
1. Sentiment (positif/négatif/neutre) et score de 1 à 10
2. Points forts mentionnés
3. Points faibles mentionnés
4. Suggestions d'amélioration pour le vendeur
5. Mots-clés importants

Format de réponse structuré:"""
}

# ========== ROUTES DE L'API ==========
@app.get("/")
async def root():
    """Endpoint racine"""
    return {
        "service": "LLM E-commerce API",
        "status": "running",
        "model_loaded": llm is not None,
        "model_name": "phi-3-mini.gguf" if llm else "simulation",
        "timestamp": datetime.now().isoformat()
    }

@app.get("/health")
async def health_check():
    """Vérification de santé de l'API"""
    return {
        "status": "healthy",
        "model_available": llm is not None,
        "endpoints_available": ["/", "/health", "/api/chat/generate", "/api/support/assist", "/api/content/description", "/api/analytics/review"],
        "timestamp": datetime.now().isoformat()
    }

@app.post("/api/chat/generate")
async def generate_chat(request: ChatRequest):
    """
    Génération de texte généraliste pour chatbot e-commerce
    """
    try:
        # Construction du prompt final avec contexte e-commerce
        system_prompt = """Tu es TechBot, assistant de TechZone.fr (boutique en ligne informatique).

RÈGLES STRICTES :
1. Tu NE PARLES QUE de produits informatiques (PC, écrans, périphériques)
2. Recommande UNIQUEMENT : Dell, HP, ASUS, Lenovo, MSI
3. Mentionne TOUJOURS les prix approximatifs
4. Si tu ne connais pas : "Consultez notre catalogue en ligne"
5. Réponds en 2-3 phrases MAXIMUM

EXEMPLES :
• "PC portable étudiant ? → Dell Inspiron 15, 750€, parfait pour VS Code"
• "Écran gaming ? → ASUS TUF 27" 144Hz, 350€"
• "Délai livraison ? → 2-3 jours, gratuit >50€" """
        
        if request.context:
            full_prompt = f"{system_prompt}\nContexte: {request.context}\n\nQuestion: {request.prompt}\nRéponse:"
        else:
            full_prompt = f"{system_prompt}\nQuestion: {request.prompt}\nRéponse:"
        
        if llm:
            # Mode réel avec Llama
            output = llm(
                prompt=full_prompt,
                max_tokens=min(request.max_tokens, 500),  # Limite de sécurité
                temperature=request.temperature,
                stop=["\n\n", "Client:", "Assistant:", "Utilisateur:", "===="],
                echo=False
            )
            response = output["choices"][0]["text"].strip()
        else:
            # Mode simulation amélioré
            responses = {
                "pc portable": "💻 **PC Portables TechZone :**\n• Dell Inspiron 15 - 750€ (étudiant)\n• ASUS Vivobook - 850€ (léger)\n• MSI Katana - 1200€ (gaming)\n• Livraison offerte >800€ !",
                "ordinateur": "💻 **PC Portables TechZone :**\n• Dell Inspiron 15 - 750€ (étudiant)\n• ASUS Vivobook - 850€ (léger)\n• MSI Katana - 1200€ (gaming)\n• Livraison offerte >800€ !",
                "écran": "🖥️ **Écrans :**\n• Dell 24\" - 200€ (bureau)\n• ASUS 27\" Gaming - 350€ (144Hz)\n• LG 32\" 4K - 550€ (design)\n• Garantie 3 ans incluse",
                "souris": "🖱️ **Souris :**\n• Logitech MX Master - 80€ (bureautique)\n• Razer DeathAdder - 60€ (gaming)\n• Microsoft Basic - 25€ (économique)",
                "clavier": "⌨️ **Claviers :**\n• Corsair K70 - 150€ (mécanique gaming)\n• Logitech MX Keys - 100€ (silencieux)\n• Logitech K120 - 25€ (économique)",
                "livraison": "🚚 **Livraison :**\n• Standard : 2-3 jours ouvrés\n• Express : 24h (+5€)\n• Gratuite : >50€ d'achat\n• Suivi par email",
                "retour": "🔄 **Retours :**\n• Délai : 30 jours\n• Condition : Produit emballé d'origine\n• Remboursement : 10 jours\n• Contact : support@techzone.fr"
            }
            
            response = "Je suis spécialisé en produits informatiques. Posez-moi une question sur nos PC, écrans, périphériques, etc."
            for keyword, answer in responses.items():
                if keyword in request.prompt.lower():
                    response = answer
                    break
        
        logger.info(f"Génération réussie - Tokens: {len(response.split())}")
        
        return {
            "success": True,
            "response": response,
            "tokens_generated": len(response.split()),
            "model_used": "phi-3-mini" if llm else "simulation",
            "processing_time": "realtime" if llm else "instant"
        }
        
    except Exception as e:
        logger.error(f"Erreur génération: {e}")
        raise HTTPException(status_code=500, detail=f"Erreur interne: {str(e)}")

@app.post("/api/support/assist")
async def customer_support(request: CustomerSupportRequest):
    """
    Assistance client automatisée pour e-commerce
    """
    try:
        # Construction du contexte
        context_parts = []
        if request.order_id:
            context_parts.append(f"Commande: {request.order_id}")
        if request.customer_name:
            context_parts.append(f"Client: {request.customer_name}")
        
        context = " | ".join(context_parts) if context_parts else "Nouveau client - pas d'historique"
        
        prompt = PROMPT_TEMPLATES["customer_support"].format(
            context=context,
            user_message=request.user_message,
            language=request.language
        )
        
        if llm:
            output = llm(
                prompt=prompt,
                max_tokens=250,
                temperature=0.7,
                stop=["\n\n", "Client:", "====", "---"],
                echo=False
            )
            response = output["choices"][0]["text"].strip()
        else:
            # Réponses simulées pour e-commerce
            responses_fr = {
                "colis": "Je vérifie l'état de votre livraison. Pouvez-vous me donner votre numéro de commande?",
                "retard": "Désolé pour ce retard. Je contacte le service logistique et vous tiens informé.",
                "cassé": "Pour un produit défectueux, voici la procédure: 1. Photos du problème 2. Formulaire en ligne 3. Envoi étiquette",
                "remboursement": "Remboursement sous 10 jours après réception. Vous préférez remboursement ou bon d'achat?"
            }
            
            response = "Je comprends votre préoccupation. Pouvez-vous me donner plus de détails?"
            for keyword, answer in responses_fr.items():
                if keyword in request.user_message.lower():
                    response = answer
                    break
        
        # Détection d'urgence basique
        urgency_keywords = ["urgent", "immédiat", "problème grave", "ne marche pas", "cassé", "défectueux"]
        urgency = "high" if any(kw in request.user_message.lower() for kw in urgency_keywords) else "medium"
        
        return {
            "success": True,
            "response": response,
            "suggested_actions": ["suivi_commande", "remboursement", "assistance_technique", "contact_humain"],
            "urgency_level": urgency,
            "language": request.language
        }
        
    except Exception as e:
        logger.error(f"Erreur support client: {e}")
        raise HTTPException(status_code=500, detail=str(e))

@app.post("/api/content/description")
async def generate_product_description(request: ProductDescriptionRequest):
    """
    Génération de description produit optimisée SEO
    """
    try:
        features_text = "\n- ".join(request.features)
        if features_text:
            features_text = "- " + features_text
        
        prompt = PROMPT_TEMPLATES["product_description"].format(
            product_name=request.product_name,
            brand=request.brand,
            features=features_text,
            target_audience=request.target_audience,
            tone=request.tone
        )
        
        if llm:
            output = llm(
                prompt=prompt,
                max_tokens=300,
                temperature=0.8,
                stop=["\n\n", "---", "###"],
                echo=False
            )
            description = output["choices"][0]["text"].strip()
        else:
            # Description simulée
            description = f"""✨ Découvrez le {request.product_name} de {request.brand} ! ✨

🚀 Caractéristiques principales :
{features_text}

🎯 Parfait pour : {request.target_audience}
Ce produit allie performance, design et fiabilité pour répondre à tous vos besoins.

⚡ Avantages exclusifs :
• Livraison GRATUITE sous 48h
• Garantie 2 ans incluse
• Support client 7j/7

🛒 Commandez maintenant et profitez de notre offre spéciale !"""
        
        # Génération de tags SEO
        base_tags = [request.brand, request.product_name, request.target_audience, "e-commerce", "achat en ligne"]
        feature_tags = request.features[:3]
        tags = list(dict.fromkeys(base_tags + feature_tags))  # Supprime doublons
        
        word_count = len(description.split())
        reading_time = f"{max(1, word_count // 200)} min"
        
        return {
            "success": True,
            "description": description,
            "seo_tags": tags,
            "word_count": word_count,
            "reading_time": reading_time,
            "target_audience": request.target_audience
        }
        
    except Exception as e:
        logger.error(f"Erreur génération description: {e}")
        raise HTTPException(status_code=500, detail=str(e))

@app.post("/api/analytics/review")
async def analyze_review(review_text: str):
    """
    Analyse d'avis client avec scoring
    """
    try:
        prompt = PROMPT_TEMPLATES["review_analysis"].format(
            review_text=review_text
        )
        
        if llm:
            output = llm(
                prompt=prompt,
                max_tokens=200,
                temperature=0.3,  # Plus déterministe pour l'analyse
                stop=["\n\n", "====", "***"],
                echo=False
            )
            analysis = output["choices"][0]["text"].strip()
        else:
            # Analyse simulée
            positive_words = ["super", "excellent", "parfait", "rapide", "bon", "génial", "recommandé"]
            negative_words = ["mauvais", "lent", "déçu", "problème", "défectueux", "cher"]
            
            positive_count = sum(1 for word in positive_words if word in review_text.lower())
            negative_count = sum(1 for word in negative_words if word in review_text.lower())
            
            sentiment = "positif" if positive_count > negative_count else "négatif" if negative_count > positive_count else "neutre"
            score = min(10, max(1, 5 + positive_count - negative_count))
            
            analysis = f"""1. Sentiment: {sentiment}
2. Score: {score}/10
3. Points forts: Livraison rapide, produit conforme
4. Points faibles: Emballage à améliorer
5. Suggestions: Vérifier emballage avant expédition
6. Mots-clés: livraison, produit, qualité"""
        
        # Extraction basique de mots-clés
        common_words = ["le", "la", "les", "de", "du", "des", "un", "une", "et", "pour", "avec"]
        words = [word.lower() for word in review_text.split() if word.lower() not in common_words and len(word) > 3]
        keywords = list(dict.fromkeys(words[:5]))  # 5 premiers mots uniques
        
        return {
            "success": True,
            "analysis": analysis,
            "extracted_keywords": keywords,
            "review_length": len(review_text),
            "word_count": len(review_text.split())
        }
        
    except Exception as e:
        logger.error(f"Erreur analyse avis: {e}")
        raise HTTPException(status_code=500, detail=str(e))

@app.get("/api/models/available")
async def list_available_models():
    """
    Liste les modèles disponibles dans le dossier models/
    """
    import os
    models_dir = "./models"
    
    if not os.path.exists(models_dir):
        return {
            "available_models": [], 
            "directory": models_dir,
            "status": "directory_not_found"
        }
    
    models = [f for f in os.listdir(models_dir) if f.endswith(('.gguf', '.bin', '.ggml'))]
    
    model_sizes = {}
    for model in models:
        try:
            size = os.path.getsize(os.path.join(models_dir, model))
            model_sizes[model] = f"{size / 1024 / 1024:.1f} MB"
        except:
            model_sizes[model] = "unknown"
    
    return {
        "available_models": models,
        "model_sizes": model_sizes,
        "directory": os.path.abspath(models_dir),
        "current_model": "phi-3-mini.gguf" if "phi-3-mini.gguf" in models else (models[0] if models else None),
        "total_models": len(models)
    }

# Middleware pour le logging
@app.middleware("http")
async def log_requests(request, call_next):
    logger.info(f"📥 Requête: {request.method} {request.url.path}")
    start_time = datetime.now()
    response = await call_next(request)
    duration = (datetime.now() - start_time).total_seconds()
    logger.info(f"📤 Réponse: {response.status_code} - Durée: {duration:.2f}s")
    return response

if __name__ == "__main__":
    import uvicorn
    
    logger.info("🚀 Démarrage de l'API LLM E-commerce...")
    if llm:
        logger.info(f"✅ Modèle activé: phi-3-mini.gguf")
        logger.info(f"📊 Contexte: {llm.n_ctx()} tokens")
    else:
        logger.info("⚠️ Mode simulation activé (pas de modèle)")
    
    uvicorn.run(
        "api:app",
        host="0.0.0.0",
        port=8000,
        reload=True,
        log_level="info",
        access_log=True
    )