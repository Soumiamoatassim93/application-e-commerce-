import traceback

print("🔍 Débogage chargement modèle...")
try:
    from llama_cpp import Llama
    print("✅ Import Llama réussi")
    
    # Test de chargement
    llm = Llama(
        model_path="./models/tinyllama.gguf",
        n_ctx=256,
        n_threads=2,
        verbose=True
    )
    
    print("🎉 Modèle chargé avec succès!")
    
except Exception as e:
    print(f"❌ ERREUR COMPLÈTE:")
    print(f"Type: {type(e).__name__}")
    print(f"Message: {str(e)}")
    print(f"Traceback complet:")
    traceback.print_exc()
    
    # Vérification supplémentaire
    import sys
    print(f"\n📋 Info système:")
    print(f"Python: {sys.version}")
    print(f"Architecture: {sys.maxsize > 2**32 and '64-bit' or '32-bit'}")
