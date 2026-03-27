// Services/ChatbotService.cs - Version avec RAG
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text;
using WebApplication1.Models;
using WebApplication1.Models.Chat;

namespace WebApplication1.Services
{
    public class ChatbotService : IChatbotService
    {
        private readonly IProductService _productService;
        private readonly IGoogleAIService _googleAIService;
        private readonly IRAGService _ragService;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ChatbotService> _logger;
        private const string PRODUCT_CONTEXT_CACHE_KEY = "ProductContext";

        public ChatbotService(
            IProductService productService,
            IGoogleAIService googleAIService,
            IRAGService ragService,
            IMemoryCache cache,
            ILogger<ChatbotService> logger)
        {
            _productService = productService;
            _googleAIService = googleAIService;
            _ragService = ragService;
            _cache = cache;
            _logger = logger;
        }

        public async Task<ChatResponse> ProcessMessageAsync(ChatRequest request)
        {
            try
            {
                _logger.LogInformation("📝 Traitement d'un message de chat");

                var userMessage = request.Messages.LastOrDefault();

                if (userMessage == null || string.IsNullOrWhiteSpace(userMessage.Content))
                {
                    return new ChatResponse
                    {
                        Success = false,
                        Error = "Message utilisateur vide"
                    };
                }

                _logger.LogInformation("💬 Message utilisateur: {Message}", userMessage.Content);

                // ==================== ÉTAPE 1 : RECHERCHE RAG ====================
                // Chercher des documents pertinents dans la base de connaissances
                var relevantDocs = await _ragService.SearchRelevantDocumentsAsync(
                    userMessage.Content,
                    maxResults: 3
                );

                string reply;

                // ==================== ÉTAPE 2 : GÉNÉRATION DE RÉPONSE ====================
                if (relevantDocs.Any())
                {
                    // Si des documents pertinents sont trouvés, utiliser RAG
                    _logger.LogInformation("📚 {Count} documents RAG trouvés, génération de réponse enrichie",
                        relevantDocs.Count);

                    reply = await _ragService.GenerateEnrichedResponseAsync(
                        userMessage.Content,
                        relevantDocs
                    );
                }
                else
                {
                    // Sinon, utiliser le contexte produits classique
                    _logger.LogInformation("🛒 Aucun document RAG, utilisation du contexte produits");

                    var productContext = await GetProductContextAsync();
                    reply = await _googleAIService.GenerateResponseAsync(
                        userMessage.Content,
                        productContext
                    );
                }

                _logger.LogInformation("✅ Réponse générée: {Reply}",
                    reply.Substring(0, Math.Min(50, reply.Length)));

                // Construire la conversation complète
                var conversation = new List<ChatMessage>(request.Messages)
                {
                    new ChatMessage
                    {
                        Role = "assistant",
                        Content = reply,
                        Timestamp = DateTime.Now
                    }
                };

                return new ChatResponse
                {
                    Success = true,
                    Reply = reply,
                    Conversation = conversation
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur dans ProcessMessageAsync");

                return new ChatResponse
                {
                    Success = false,
                    Error = "Désolé, je rencontre un problème technique. Veuillez réessayer.",
                    Conversation = request.Messages
                };
            }
        }

        public async Task<string> GetProductContextAsync()
        {
            return await _cache.GetOrCreateAsync(PRODUCT_CONTEXT_CACHE_KEY, async entry =>
            {
                _logger.LogInformation("🔄 Génération du contexte produits (cache manquant)");

                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);

                var products = await _productService.GetAllProductsAsync();

                if (products == null || !products.Any())
                {
                    _logger.LogWarning("⚠️ Aucun produit disponible pour le contexte");
                    return "Aucun produit disponible actuellement.";
                }

                var context = new StringBuilder();
                context.AppendLine("=== CATALOGUE PRODUITS ===\n");

                foreach (var product in products)
                {
                    context.AppendLine($"📦 {product.Name}");
                    context.AppendLine($"   💰 Prix: {product.Price:C2}");

                    if (!string.IsNullOrEmpty(product.Description))
                    {
                        var shortDesc = product.Description.Length > 150
                            ? product.Description.Substring(0, 150) + "..."
                            : product.Description;
                        context.AppendLine($"   📝 {shortDesc}");
                    }

                    if (product.Category != null)
                    {
                        context.AppendLine($"   🏷️ Catégorie: {product.Category.Name}");
                    }

                    context.AppendLine();
                }

                var finalContext = context.ToString();
                _logger.LogInformation("✅ Contexte généré: {ProductCount} produits, {Length} caractères",
                    products.Count, finalContext.Length);

                return finalContext;
            });
        }
    }
}