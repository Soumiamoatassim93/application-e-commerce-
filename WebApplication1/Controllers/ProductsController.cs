using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication1.DTOs;
using WebApplication1.Services;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace WebApplication1.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IProductService _service;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(IProductService service, ILogger<ProductsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Create()
        {
            _logger.LogInformation("=== ProductsController.Create() GET ===");

            var categories = _service.GetCategories();

            _logger.LogInformation($"Catégories reçues du service: {categories?.Count ?? 0}");

            // Créez toujours une liste, même vide
            var categoryList = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "-- Sélectionnez une catégorie --" }
            };

            if (categories != null && categories.Count > 0)
            {
                categoryList.AddRange(categories
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.Name
                    })
                    .ToList());
            }

            _logger.LogInformation($"Options dans ViewBag.Categories: {categoryList.Count}");

            ViewBag.Categories = categoryList;

            return View(new ProductCreateDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([FromForm] ProductCreateDto dto)
        {
            _logger.LogInformation("=== ProductsController.Create() POST ===");

            // Log TOUTES les données de la requête
            _logger.LogInformation("=== Toutes les données de la requête ===");
            foreach (var key in Request.Form.Keys)
            {
                _logger.LogInformation($"{key}: '{Request.Form[key]}'");
            }

            // Log aussi les en-têtes
            _logger.LogInformation("=== En-têtes de la requête ===");
            foreach (var header in Request.Headers)
            {
                _logger.LogInformation($"{header.Key}: {header.Value}");
            }

            _logger.LogInformation($"DTO - Name: '{dto.Name}'");
            _logger.LogInformation($"DTO - CategoryId: {dto.CategoryId}");
            _logger.LogInformation($"DTO - Price: {dto.Price}");
            _logger.LogInformation($"DTO - Description: '{dto.Description}'");
            _logger.LogInformation($"DTO - ImageUrl: '{dto.ImageUrl}'");

            // Essayez de récupérer manuellement les valeurs
            if (dto.CategoryId == 0)
            {
                var categoryIdStr = Request.Form["CategoryId"].ToString();
                _logger.LogInformation($"CategoryId brut: '{categoryIdStr}'");

                if (int.TryParse(categoryIdStr, out var categoryId))
                {
                    dto.CategoryId = categoryId;
                    _logger.LogInformation($"CategoryId parsé: {dto.CategoryId}");
                }
            }

            if (dto.Price == 0)
            {
                var priceStr = Request.Form["Price"].ToString();
                _logger.LogInformation($"Prix brut: '{priceStr}'");

                if (decimal.TryParse(priceStr, out var price))
                {
                    dto.Price = price;
                    _logger.LogInformation($"Prix parsé: {dto.Price}");
                }
                else
                {
                    // Essayez avec différents formats
                    var cultureFr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
                    if (decimal.TryParse(priceStr, cultureFr, out var priceFr))
                    {
                        dto.Price = priceFr;
                        _logger.LogInformation($"Prix parsé (fr-FR): {dto.Price}");
                    }
                    else
                    {
                        var cultureEn = System.Globalization.CultureInfo.GetCultureInfo("en-US");
                        if (decimal.TryParse(priceStr, cultureEn, out var priceEn))
                        {
                            dto.Price = priceEn;
                            _logger.LogInformation($"Prix parsé (en-US): {dto.Price}");
                        }
                    }
                }
            }

            // Si Description est vide, essayez de la récupérer
            if (string.IsNullOrEmpty(dto.Description))
            {
                dto.Description = Request.Form["Description"].ToString();
                _logger.LogInformation($"Description récupérée: '{dto.Description}'");
            }

            // Si ImageUrl est vide, essayez de la récupérer
            if (string.IsNullOrEmpty(dto.ImageUrl))
            {
                dto.ImageUrl = Request.Form["ImageUrl"].ToString();
                _logger.LogInformation($"ImageUrl récupérée: '{dto.ImageUrl}'");
            }

            // Validez manuellement
            if (dto.CategoryId <= 0)
            {
                ModelState.AddModelError("CategoryId", "Veuillez sélectionner une catégorie");
                _logger.LogWarning("CategoryId invalide après traitement: {CategoryId}", dto.CategoryId);
            }

            if (dto.Price <= 0)
            {
                ModelState.AddModelError("Price", "Le prix doit être supérieur à 0");
                _logger.LogWarning("Prix invalide après traitement: {Price}", dto.Price);
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _logger.LogInformation("ModelState est valide, création du produit...");
                    _service.Create(dto);
                    _logger.LogInformation($"Produit '{dto.Name}' créé avec succès!");

                    TempData["SuccessMessage"] = $"Le produit '{dto.Name}' a été créé avec succès!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la création du produit");
                    ViewData["ErrorMessage"] = $"Erreur: {ex.Message}";
                }
            }
            else
            {
                _logger.LogWarning("ModelState invalide après traitement manuel");
                _logger.LogWarning($"Nombre d'erreurs: {ModelState.ErrorCount}");
                ViewData["ErrorMessage"] = "Veuillez corriger les erreurs dans le formulaire.";

                foreach (var key in ModelState.Keys)
                {
                    var state = ModelState[key];
                    foreach (var error in state.Errors)
                    {
                        _logger.LogWarning($"- Champ '{key}': {error.ErrorMessage}");
                    }
                }
            }

            // Rechargez les catégories
            var categories = _service.GetCategories();
            var categoryList = new List<SelectListItem>
    {
        new SelectListItem { Value = "", Text = "-- Sélectionnez une catégorie --" }
    };

            if (categories != null && categories.Count > 0)
            {
                categoryList.AddRange(categories
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.Name,
                        Selected = (dto.CategoryId == c.CategoryId)
                    })
                    .ToList());
            }

            ViewBag.Categories = categoryList;

            return View(dto);
        }
    }
}
   
