using Library_Project.Data.Entities;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class SeedDb
    {
        private readonly DataContext _context;
        private readonly IUserHelper _userHelper;
        private readonly Random _random;
        public SeedDb(DataContext context, IUserHelper userHelper)
        {
            _context = context;
            _userHelper = userHelper;
            _random = new Random();
        }

        public async Task SeedAsync()
        {
            await _context.Database.MigrateAsync();

            await _userHelper.CheckRoleAsync("Admin");
            await _userHelper.CheckRoleAsync("Reader");
            await _userHelper.CheckRoleAsync("Employee");
            await _userHelper.CheckRoleAsync("Anonymous");


            var user = await _userHelper.GetUserByEmailAsync("ap.almeidapm@gmail.com");
            if(user == null)
            {
                user = new User
                {
                    FirstName = "Ana",
                    LastName = "Morais",
                    Email = "ap.almeidapm@gmail.com",
                    UserName = "ap.almeidapm@gmail.com",
                    PhoneNumber = "846374837"
                };

                var result = await _userHelper.AddUserAsync(user, "123456");
                if(result != IdentityResult.Success)
                {
                    throw new InvalidOperationException("Could not create the user in seeder");
                }

                await _userHelper.AddUserToRoleAsync(user, "Admin");
                var token = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
                await _userHelper.ConfirmEmailAsync(user, token);
            }

            var isInRole = await _userHelper.IsUserInRoleAsync(user, "Admin");
            if (!isInRole)
            {
                await _userHelper.AddUserToRoleAsync(user, "Admin");
            }

            if (!_context.Categories.Any())
            {
                await SeedCategoriesAsync();
            }

            if (!_context.Books.Any())
            {
                await SeedBooksAsync(user);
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

        private async Task SeedBooksAsync(User user)
        {
            var romance = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Romance");
            var ficcao = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Ficção");

            _context.Books.Add(new Book
            {
                Title = "Vidas Secas",
                Author = "Graciliano Ramos",
                Publisher = "Record",
                YearOfPublication = 1938,
                Stock = 5,
                Category = romance,
                User = user
            });

            _context.Books.Add(new Book
            {
                Title = "Cem Anos de Solidão",
                Author = "Gabriel García Márquez",
                Publisher = "Dom Quixote",
                YearOfPublication = 1967,
                Stock = 3,
                Category = romance,
                User = user
            });

            await _context.SaveChangesAsync();
        }

        
    }
}
