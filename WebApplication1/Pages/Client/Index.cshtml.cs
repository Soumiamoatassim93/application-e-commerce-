using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;
using CartItem = WebApplication1.Services.CartItem;

namespace WebApplication1.Pages.Products
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _context;
        private readonly CartService _cartService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(AppDbContext context, CartService cartService, ILogger<IndexModel> logger)
        {
            _context = context;
            _cartService = cartService;
            _logger = logger;
        }

        public List<Product> Products { get; set; } = new();
        public List<string> Categories { get; set; } = new();

        // Récupère l'ID utilisateur
        private string GetUserId()
        {
            try
            {
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userId = User.Identity.Name ?? "authenticated-user";
                    _logger.LogInformation($"🔵 GetUserId - Authentifié: {userId}");
                    return userId;
                }

                // Pour les utilisateurs non authentifiés
                if (Request.Cookies.TryGetValue("guestId", out var guestId))
                {
                    _logger.LogInformation($"🔵 GetUserId - Guest existant: {guestId}");
                    return guestId;
                }

                // Génère un nouvel ID invité
                var newGuestId = Guid.NewGuid().ToString();
                Response.Cookies.Append("guestId", newGuestId, new CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddDays(7),
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Strict
                });

                _logger.LogInformation($"🔵 GetUserId - Nouveau guest: {newGuestId}");
                return newGuestId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans GetUserId");
                return "error-user";
            }
        }

        public async Task OnGetAsync()
        {
            try
            {
                _logger.LogInformation("🟢 OnGetAsync - Début");
                Products = await _context.Products
                    .Include(p => p.Category)
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();

                Categories = await _context.Categories
                    .Select(c => c.Name)
                    .ToListAsync();

                _logger.LogInformation($"🟢 OnGetAsync - {Products.Count} produits chargés");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔴 Erreur lors du chargement des produits");
            }
        }

        // Handler pour récupérer le panier
        public async Task<JsonResult> OnGetCartAsync()
        {
            try
            {
                var userId = GetUserId();
                _logger.LogInformation($"🔵 OnGetCartAsync - UserId: {userId}");

                var cart = await _cartService.GetCartAsync(userId);
                _logger.LogInformation($"✅ OnGetCartAsync - {cart.Count} articles dans le panier");

                return new JsonResult(cart);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔴 Erreur lors de la récupération du panier");
                return new JsonResult(new { error = "Impossible de charger le panier", details = ex.Message })
                {
                    StatusCode = 500
                };
            }
        }

        // Handler pour ajouter un produit au panier
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> OnPostAddToCartAsync(
            [FromForm] int productId,
            [FromForm] string productName,
            [FromForm] double price,
            [FromForm] string? imageUrl)
        {
            try
            {
                _logger.LogInformation($"🔵 OnPostAddToCartAsync - Début");
                _logger.LogInformation($"🔵 Données reçues: Id={productId}, Name={productName}, Price={price}, Image={imageUrl}");

                // Validation
                if (productId <= 0 || price < 0 || string.IsNullOrEmpty(productName))
                {
                    _logger.LogWarning($"⚠️ Données invalides: Id={productId}, Price={price}, Name={productName}");
                    return new JsonResult(new { error = "Données invalides" })
                    {
                        StatusCode = 400
                    };
                }

                var userId = GetUserId();
                _logger.LogInformation($"🔵 UserId: {userId}");

                var cart = await _cartService.GetCartAsync(userId);
                _logger.LogInformation($"🔵 Panier avant: {cart.Count} articles");

                var existingItem = cart.FirstOrDefault(x => x.ProductId == productId);

                if (existingItem != null)
                {
                    existingItem.Quantity++;
                    _logger.LogInformation($"🔵 Article existant - Nouvelle quantité: {existingItem.Quantity}");
                }
                else
                {
                    var newItem = new CartItem
                    {
                        ProductId = productId,
                        ProductName = productName,
                        Price = price,
                        Quantity = 1,
                        ImageUrl = imageUrl
                    };
                    cart.Add(newItem);
                    _logger.LogInformation($"🔵 Nouvel article ajouté: {productName}");
                }

                await _cartService.SaveCartAsync(userId, cart);
                _logger.LogInformation($"✅ Panier après: {cart.Count} articles");

                return new JsonResult(new
                {
                    success = true,
                    cart,
                    message = "Produit ajouté avec succès"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔴 Erreur lors de l'ajout au panier");
                return new JsonResult(new
                {
                    error = "Impossible d'ajouter au panier",
                    details = ex.Message
                })
                {
                    StatusCode = 500
                };
            }
        }

        // Handler pour mettre à jour la quantité
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> OnPostUpdateQuantityAsync(
            [FromForm] int productId,
            [FromForm] int quantity)
        {
            try
            {
                _logger.LogInformation($"🔵 OnPostUpdateQuantityAsync - Id={productId}, Quantity={quantity}");

                if (productId <= 0 || quantity < 0)
                {
                    return new JsonResult(new { error = "Données invalides" })
                    {
                        StatusCode = 400
                    };
                }

                var userId = GetUserId();
                var cart = await _cartService.GetCartAsync(userId);
                var item = cart.FirstOrDefault(x => x.ProductId == productId);

                if (item != null)
                {
                    if (quantity <= 0)
                    {
                        cart.Remove(item);
                        _logger.LogInformation($"🔵 Article supprimé: {productId}");
                    }
                    else
                    {
                        item.Quantity = quantity;
                        _logger.LogInformation($"🔵 Quantité mise à jour: {productId} -> {quantity}");
                    }
                }

                await _cartService.SaveCartAsync(userId, cart);
                return new JsonResult(new { success = true, cart });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔴 Erreur lors de la mise à jour de la quantité");
                return new JsonResult(new { error = "Impossible de mettre à jour la quantité" })
                {
                    StatusCode = 500
                };
            }
        }

        // Handler pour vider le panier
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> OnPostClearCartAsync()
        {
            try
            {
                _logger.LogInformation("🔵 OnPostClearCartAsync - Début");
                var userId = GetUserId();
                await _cartService.ClearCartAsync(userId);
                _logger.LogInformation($"✅ Panier vidé pour: {userId}");
                return new JsonResult(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔴 Erreur lors de la suppression du panier");
                return new JsonResult(new { error = "Impossible de vider le panier" })
                {
                    StatusCode = 500
                };
            }
        }
    }
}