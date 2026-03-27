// Services/ProductSearchService.cs
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IProductSearchService
    {
        Task<List<Product>> SearchProductsAsync(string query, int limit = 10);
        Task<List<Product>> SearchByCategoryAsync(string category, decimal? maxPrice = null);
        Task<List<Product>> FindSimilarProductsAsync(int productId, int limit = 5);
    }

    public class ProductSearchService : IProductSearchService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ProductSearchService> _logger;

        public ProductSearchService(AppDbContext context, ILogger<ProductSearchService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<Product>> SearchProductsAsync(string query, int limit = 10)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(query))
                    return await _context.Products.Take(limit).ToListAsync();

                // Recherche simple par nom/description/catégorie
                var products = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.Name.Contains(query) ||
                                p.Description.Contains(query) ||
                                (p.Category != null && p.Category.Name.Contains(query)))
                    .Take(limit)
                    .ToListAsync();

                _logger.LogInformation($"Recherche produits: '{query}' → {products.Count} résultats");
                return products;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur recherche produits");
                return new List<Product>();
            }
        }

        public async Task<List<Product>> SearchByCategoryAsync(string category, decimal? maxPrice = null)
        {
            var query = _context.Products.Where(p => p.Category != null && p.Category.Name == category);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice.Value);

            return await query.Take(10).ToListAsync();
        }

        public async Task<List<Product>> FindSimilarProductsAsync(int productId, int limit = 5)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return new List<Product>();

            return await _context.Products
                .Where(p => p.Category == product.Category && p.Id != productId)
                .OrderBy(p => Math.Abs(p.Price - product.Price))
                .Take(limit)
                .ToListAsync();
        }

        // Recherche avancée avec filtres
        public async Task<List<Product>> AdvancedSearchAsync(
            string? query = null,
            string? category = null,
            string? brand = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            int limit = 20)
        {
            var productsQuery = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(query))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(query) ||
                    p.Description.Contains(query) ||
                    (p.Category != null && p.Category.Name.Contains(query)));
            }

            if (!string.IsNullOrEmpty(category))
                productsQuery = productsQuery.Where(p => p.Category != null && p.Category.Name == category);


            if (minPrice.HasValue)
                productsQuery = productsQuery.Where(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                productsQuery = productsQuery.Where(p => p.Price <= maxPrice.Value);

            return await productsQuery
                .OrderBy(p => p.Price)
                .Take(limit)
                .ToListAsync();
        }
    }
}