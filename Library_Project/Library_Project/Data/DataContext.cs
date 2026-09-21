using Library_Project.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class DataContext : DbContext
    {
        public DbSet<Book> Books { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<Reader> Reader { get; set; }
        public DbSet<Loan> Loan { get; set; }
        public DbSet<Reservation> Reservation { get; set; }
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
            
        }
    }
}
