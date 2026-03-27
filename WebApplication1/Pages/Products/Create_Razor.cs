using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication1.Models;
using System.Collections.Generic;
using System.Linq;

namespace WebApplication1.Pages.Products
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _context;

        public CreateModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Product Product { get; set; }

        public List<SelectListItem> CategoryOptions { get; set; }

        public IActionResult OnGet()
        {
            // Initialiser le produit
            Product = new Product();

            // Charger les catégories
            LoadCategories();
            return Page();
        }

        public IActionResult OnPost()
        {
            LoadCategories();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Valider la catégorie
            if (Product.CategoryId <= 0)
            {
                ModelState.AddModelError("Product.CategoryId", "Sélectionnez une catégorie valide");
                return Page();
            }

            try
            {
                _context.Products.Add(Product);
                _context.SaveChanges();
                return RedirectToPage("./Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Erreur lors de l'enregistrement");
                return Page();
            }
        }

        private void LoadCategories()
        {
            // Initialiser avec une liste vide
            CategoryOptions = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Value = "",
                    Text = "-- Sélectionnez une catégorie --",
                    Selected = true
                }
            };

            // Vérifier si le contexte existe
            if (_context == null)
            {
                CategoryOptions.Add(new SelectListItem
                {
                    Value = "0",
                    Text = "Erreur : Contexte non disponible"
                });
                return;
            }

            try
            {
                // Vérifier si Categories DbSet existe
                if (_context.Categories == null)
                {
                    CategoryOptions.Add(new SelectListItem
                    {
                        Value = "0",
                        Text = "Base de données non configurée"
                    });
                    return;
                }

                var categories = _context.Categories
                    .OrderBy(c => c.Name)
                    .ToList();

                foreach (var category in categories)
                {
                    CategoryOptions.Add(new SelectListItem
                    {
                        Value = category.CategoryId.ToString(),
                        Text = category.Name
                    });
                }

                // Si aucune catégorie n'existe
                if (categories.Count == 0)
                {
                    CategoryOptions.Add(new SelectListItem
                    {
                        Value = "0",
                        Text = "Aucune catégorie disponible (créez-en d'abord)"
                    });
                }
            }
            catch (System.Exception ex)
            {
                CategoryOptions.Add(new SelectListItem
                {
                    Value = "0",
                    Text = $"Erreur : {ex.Message}"
                });
            }
        }
    }
}