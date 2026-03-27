using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IProductService
    {
        Task<List<Product>> GetAllProductsAsync();
        List<Category> GetCategories();
        Task<List<Product>> SearchProductsAsync(string searchTerm);
        Task<Product?> GetProductByIdAsync(int id);
        void Create(ProductCreateDto dto);
        List<Product>? GetCachedProducts();
        List<Category>? GetCachedCategories();
    }

    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ProductService> _logger;
        private readonly IMemoryCache _cache;

        private const string PRODUCTS_CACHE = "products_cache";
        private const string CATEGORIES_CACHE = "categories_cache";

        public ProductService(
            AppDbContext context,
            ILogger<ProductService> logger,
            IMemoryCache cache)
        {
            _context = context;
            _logger = logger;
            _cache = cache;
        }

        public async Task<List<Product>> GetAllProductsAsync()
        {
            return await _cache.GetOrCreateAsync(PRODUCTS_CACHE, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                entry.SlidingExpiration = TimeSpan.FromMinutes(5);

                _logger.LogInformation("📦 Chargement produits depuis la BDD");

                return await _context.Products
                    .Include(p => p.Category)
                    .AsNoTracking()
                    .ToListAsync();
            });
        }

        public List<Category> GetCategories()
        {
            return _cache.GetOrCreate(CATEGORIES_CACHE, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);

                _logger.LogInformation("🏷️ Chargement catégories depuis la BDD");

                return _context.Categories
                    .OrderBy(c => c.Name)
                    .AsNoTracking()
                    .ToList();
            });
        }

        public async Task<List<Product>> SearchProductsAsync(string searchTerm)
        {
            var products = await GetAllProductsAsync();

            if (string.IsNullOrWhiteSpace(searchTerm))
                return products;

            searchTerm = searchTerm.ToLower();

            return products.Where(p =>
                p.Name.ToLower().Contains(searchTerm) ||
                (!string.IsNullOrEmpty(p.Description) &&
                 p.Description.ToLower().Contains(searchTerm)) ||
                (p.Category != null &&
                 p.Category.Name.ToLower().Contains(searchTerm))
            ).ToList();
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            var products = await GetAllProductsAsync();
            return products.FirstOrDefault(p => p.Id == id);
        }

        public void Create(ProductCreateDto dto)
        {
            var product = new Product
            {
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                ImageUrl = dto.ImageUrl,
                CategoryId = dto.CategoryId
            };

            _context.Products.Add(product);
            _context.SaveChanges();

            _cache.Remove(PRODUCTS_CACHE);
            _cache.Remove(CATEGORIES_CACHE);
        }



        // verifier contenu de la cache
        public List<Product>? GetCachedProducts()
{
    if (_cache.TryGetValue("products_cache", out List<Product> cachedProducts))
    {
        _logger.LogInformation($"✅ Produits trouvés dans le cache : {cachedProducts.Count}");
        return cachedProducts;
    }
    else
    {
        _logger.LogInformation("⚠️ Aucun produit dans le cache actuellement.");
        return null;
    }
}

public List<Category>? GetCachedCategories()
{
    if (_cache.TryGetValue("categories_cache", out List<Category> cachedCategories))
    {
        _logger.LogInformation($"✅ Catégories trouvées dans le cache : {cachedCategories.Count}");
        return cachedCategories;
    }
    else
    {
        _logger.LogInformation("⚠️ Aucune catégorie dans le cache actuellement.");
        return null;
    }
}

    }
}
