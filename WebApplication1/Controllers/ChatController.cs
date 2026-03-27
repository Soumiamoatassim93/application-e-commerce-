// Controllers/ChatController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using WebApplication1.Models;
using WebApplication1.Models.Chat;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IChatbotService _chatbotService;
        private readonly IProductService _productService;
        private readonly ILogger<ChatController> _logger; 
        private readonly AppDbContext _context; // Pour le diagnostic

        public ChatController(
            IChatbotService chatbotService,
            IProductService productService,
            ILogger<ChatController> logger, // AJOUTÉ
            AppDbContext context = null) // Optionnel pour le diagnostic
        {
            _chatbotService = chatbotService;
            _productService = productService;
            _logger = logger; // INITIALISATION
            _context = context;

            _logger.LogInformation("✅ ChatController créé avec succès");
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
        {
            try
            {
                _logger.LogInformation("📥 Nouveau message chat reçu");

                if (request == null)
                {
                    _logger.LogWarning("❌ Requête nulle");
                    return BadRequest(new ChatResponse { Success = false, Error = "Requête invalide" });
                }

                var response = await _chatbotService.ProcessMessageAsync(request);

                _logger.LogInformation("📤 Réponse générée, succès: {Success}", response.Success);

                if (!response.Success)
                {
                    _logger.LogWarning("⚠️ Erreur chat: {Error}", response.Error);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur dans SendMessage");
                return StatusCode(500, new ChatResponse
                {
                    Success = false,
                    Error = $"Erreur: {ex.Message}"
                });
            }
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            try
            {
                _logger.LogInformation("🧪 Test endpoint appelé");

                return Ok(new
                {
                    message = "API Chat fonctionnelle",
                    status = "OK",
                    timestamp = DateTime.Now,
                    services = new
                    {
                        chatbotService = _chatbotService != null,
                        productService = _productService != null,
                        logger = _logger != null
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("echo/{message}")]
        public IActionResult Echo(string message)
        {
            try
            {
                _logger.LogInformation("🔄 Echo appelé avec: {Message}", message);

                return Ok(new
                {
                    success = true,
                    echo = message,
                    reversed = new string(message.Reverse().ToArray()),
                    length = message.Length,
                    timestamp = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur dans Echo");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("products-test")]
        public async Task<IActionResult> ProductsTest()
        {
            try
            {
                _logger.LogInformation("📦 Test produits appelé");

                var products = await _productService.GetAllProductsAsync();

                _logger.LogInformation("📊 Produits récupérés: {Count}", products?.Count);

                return Ok(new
                {
                    success = true,
                    productCount = products?.Count ?? 0,
                    hasProducts = products?.Any() == true,
                    sample = products?.Take(3).Select(p => new
                    {
                        id = p.Id,
                        name = p.Name,
                        price = p.Price,
                        category = p.Category?.Name
                    }),
                    message = products?.Any() == true ? "Produits trouvés" : "Aucun produit"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur dans ProductsTest");
                return StatusCode(500, new
                {
                    success = false,
                    error = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        [HttpGet("diagnostic")]
        public async Task<IActionResult> Diagnostic()
        {
            var diagnostics = new
            {
                timestamp = DateTime.Now,
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",

                services = new
                {
                    chatbotService = _chatbotService != null ? "✅ Injecté" : "❌ Manquant",
                    productService = _productService != null ? "✅ Injecté" : "❌ Manquant",
                    logger = _logger != null ? "✅ Injecté" : "❌ Manquant"
                },

                endpoints = new[]
                {
                    "/api/chat/test",
                    "/api/chat/echo/{message}",
                    "/api/chat/products-test",
                    "/api/chat/send (POST)"
                }
            };

            return Ok(diagnostics);
        }
    }
}