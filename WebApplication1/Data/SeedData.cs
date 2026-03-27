using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

public static class SeedData
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using (var context = new AppDbContext(
            serviceProvider.GetRequiredService<DbContextOptions<AppDbContext>>()))
        {
            if (context.Categories.Any())
            {
                return; // DB déjà peuplée
            }

            context.Categories.AddRange(
                new Category { Name = "Électronique" },
                new Category { Name = "Informatique" },
                new Category { Name = "Téléphonie" },
                new Category { Name = "Mode" },
                new Category { Name = "Maison" },
                new Category { Name = "Sport" },
                new Category { Name = "Livres" },
                new Category { Name = "Jouets" },
                new Category { Name = "Alimentation" }
            );

            context.SaveChanges();
        }
    }
}