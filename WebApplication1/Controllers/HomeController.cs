using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IProductService _productService;

        public HomeController(
            ILogger<HomeController> logger,
            IProductService productService)
        {
            _logger = logger;
            _productService = productService;
        }

        // PAGE PRODUITS (AVEC CACHE)
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("📄 Home/Index appelé");

            // 🔥 Récupération des produits (cache ou DB)
            var products = await _productService.GetAllProductsAsync();

            // 🔥 Récupération des catégories (cache ou DB)
            ViewBag.Categories = _productService.GetCategories();

            // 🔍 Vérification du contenu du cache (debug)
            var cachedProducts = _productService.GetCachedProducts();
            if (cachedProducts != null)
            {
                _logger.LogInformation("✅ Contenu du cache produits:");
                foreach (var p in cachedProducts)
                {
                    _logger.LogInformation($"[CACHE] ID={p.Id}, Nom={p.Name}, Prix={p.Price}");
                }
            }
            else
            {
                _logger.LogWarning("⚠️ Aucun produit trouvé dans le cache !");
            }

            return View(products);
        }

        // PAGE ERREUR
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
