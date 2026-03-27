using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace WebApplication1.Services
{
    public class CartService
    {
        private readonly IDatabase _db;
        private readonly ILogger<CartService> _logger;
        private readonly TimeSpan _cartTtl = TimeSpan.FromDays(7);

        public CartService(IConnectionMultiplexer redis, ILogger<CartService> logger)
        {
            _db = redis.GetDatabase();
            _logger = logger;
        }

        private string GetCartKey(string userId) => $"cart:{userId}";

        public async Task<List<CartItem>> GetCartAsync(string userId)
        {
            try
            {
                var data = await _db.StringGetAsync(GetCartKey(userId));

                if (data.HasValue)
                {
                    // CORRECTION ICI : Utilisation correcte de JsonSerializer.Deserialize
                    var cart = JsonSerializer.Deserialize<List<CartItem>>(data.ToString())
                              ?? new List<CartItem>();
                    return cart;
                }
                else
                {
                    return new List<CartItem>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du panier pour l'utilisateur {UserId}", userId);
                return new List<CartItem>();
            }
        }

        public async Task SaveCartAsync(string userId, List<CartItem> cart)
        {
            try
            {
                var json = JsonSerializer.Serialize(cart);
                await _db.StringSetAsync(GetCartKey(userId), json, _cartTtl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la sauvegarde du panier pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task AddToCartAsync(string userId, CartItem item)
        {
            var cart = await GetCartAsync(userId);

            var existingItem = cart.FirstOrDefault(i => i.ProductId == item.ProductId);
            if (existingItem != null)
            {
                existingItem.Quantity += item.Quantity;
            }
            else
            {
                cart.Add(item);
            }

            await SaveCartAsync(userId, cart);
        }

        public async Task RemoveFromCartAsync(string userId, int productId)
        {
            var cart = await GetCartAsync(userId);
            var item = cart.FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                cart.Remove(item);
                await SaveCartAsync(userId, cart);
            }
        }

        public async Task UpdateCartItemQuantityAsync(string userId, int productId, int quantity)
        {
            var cart = await GetCartAsync(userId);
            var item = cart.FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    await RemoveFromCartAsync(userId, productId);
                }
                else
                {
                    item.Quantity = quantity;
                    await SaveCartAsync(userId, cart);
                }
            }
        }

        public async Task ClearCartAsync(string userId)
        {
            await _db.KeyDeleteAsync(GetCartKey(userId));
        }

        public async Task<int> GetCartItemCountAsync(string userId)
        {
            var cart = await GetCartAsync(userId);
            return cart.Sum(item => item.Quantity);
        }

        public async Task<decimal> GetCartTotalAsync(string userId)
        {
            var cart = await GetCartAsync(userId);
            return cart.Sum(item => (decimal)item.Price * item.Quantity);
        }
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public double Price { get; set; }
        public int Quantity { get; set; }
        public string? ImageUrl { get; set; }
    }
}