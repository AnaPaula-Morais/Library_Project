using Library_Project.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class SeedDb
    {
        private readonly DataContext _context;
        private readonly Random _random;
        public SeedDb(DataContext context)
        {
            _context = context;
            _random = new Random();
        }

        public async Task SeedAsync()
        {
            await _context.Database.MigrateAsync();

            if (!_context.Categories.Any())
            {
                await SeedCategoriesAsync();
            }

            if (!_context.Books.Any())
            {
                await SeedBooksAsync();
            }
        }


        private async Task SeedCategoriesAsync()
        {
            _context.Categories.AddRange(
                new Category { Name = "Romance"},
                new Category { Name = "Ficção" },
                new Category { Name = "Tecnologia" },
                new Category { Name = "Infantil" },
                new Category { Name = "Suspense" }
            );

            await _context.SaveChangesAsync();
        }

        private async Task SeedBooksAsync()
        {
            var romance = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Romance");
            var ficcao = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Fição");

            _context.Books.Add(new Book
            {
                Title = "Vidas Secas",
                Author = "Graciliano Ramos",
                Publisher = "Record",
                YearOfPublication = 1938,
                Stock = 5,
                Category = romance 
            });

            _context.Books.Add(new Book
            {
                Title = "Cem Anos de Solidão",
                Author = "Gabriel García Márquez",
                Publisher = "Dom Quixote",
                YearOfPublication = 1967,
                Stock = 3,
                Category = romance
            });

            await _context.SaveChangesAsync();
        }

        
    }
}
