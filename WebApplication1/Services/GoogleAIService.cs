// Services/GoogleAIService.cs
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace WebApplication1.Services
{
    public class GoogleAIService : IGoogleAIService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GoogleAIService> _logger;
        private readonly string _apiKey;
        private readonly string _model;

        public GoogleAIService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<GoogleAIService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["GoogleAI:ApiKey"]
                ?? throw new InvalidOperationException("GoogleAI:ApiKey non configurée");
            _model = configuration["GoogleAI:Model"] ?? "gemini-2.0-flash-exp";

            _logger.LogInformation("✅ GoogleAIService initialisé avec le modèle: {Model}", _model);
        }

        public async Task<string> GenerateResponseAsync(string userMessage, string productContext)
        {
            try
            {
                _logger.LogInformation("🤖 Génération de réponse avec Google AI");

                // Construire le prompt avec contexte
                var systemPrompt = BuildSystemPrompt(productContext);
                var fullPrompt = $"{systemPrompt}\n\nUtilisateur: {userMessage}\n\nAssistant:";

                // Construire la requête pour l'API Gemini
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = fullPrompt }
                            }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = 0.7,
                        maxOutputTokens = 500,
                        topP = 0.95,
                        topK = 40
                    },
                    safetySettings = new[]
                    {
                        new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_MEDIUM_AND_ABOVE" },
                        new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_MEDIUM_AND_ABOVE" },
                        new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_MEDIUM_AND_ABOVE" },
                        new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_MEDIUM_AND_ABOVE" }
                    }
                };

                var jsonContent = JsonSerializer.Serialize(requestBody);
                _logger.LogDebug("📤 Requête API: {Request}", jsonContent);

                // URL de l'API Gemini
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

                var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(jsonContent, Encoding.UTF8, "application/json")
                };

                var response = await _httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                _logger.LogDebug("📥 Réponse brute: {Response}", responseContent);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("❌ Erreur API Google AI: {StatusCode} - {Content}",
                        response.StatusCode, responseContent);
                    return "Désolé, je rencontre un problème technique. Veuillez réessayer.";
                }

                // Parser la réponse
                var jsonResponse = JsonDocument.Parse(responseContent);
                var candidates = jsonResponse.RootElement.GetProperty("candidates");

                if (candidates.GetArrayLength() > 0)
                {
                    var firstCandidate = candidates[0];
                    var content = firstCandidate.GetProperty("content");
                    var parts = content.GetProperty("parts");

                    if (parts.GetArrayLength() > 0)
                    {
                        var text = parts[0].GetProperty("text").GetString();
                        _logger.LogInformation("✅ Réponse générée avec succès");
                        return text ?? "Je n'ai pas pu générer une réponse appropriée.";
                    }
                }

                _logger.LogWarning("⚠️ Aucun contenu dans la réponse de l'API");
                return "Je n'ai pas pu générer une réponse. Pouvez-vous reformuler votre question?";
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "❌ Erreur de connexion à l'API Google AI");
                return "Impossible de se connecter au service d'IA. Veuillez réessayer.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "❌ Erreur de parsing de la réponse JSON");
                return "Erreur lors du traitement de la réponse. Veuillez réessayer.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur inattendue dans GoogleAIService");
                return "Une erreur inattendue s'est produite. Veuillez réessayer.";
            }
        }

        private string BuildSystemPrompt(string productContext)
        {
            return $@"Tu es un assistant virtuel pour une boutique en ligne. Voici les informations sur les produits disponibles:

{productContext}

Consignes:
- Réponds de manière amicale et professionnelle en français
- Base tes réponses uniquement sur les produits fournis ci-dessus
- Si on te pose une question sur un produit non listé, indique poliment qu'il n'est pas disponible
- Propose des recommandations pertinentes basées sur les besoins du client
- Sois concis mais informatif (2-3 phrases maximum)
- N'invente jamais de prix ou de caractéristiques
- Si tu ne sais pas, dis-le honnêtement";
        }
    }
}