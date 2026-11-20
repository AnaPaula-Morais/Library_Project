using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class BookRepository : GenericRepository<Book>, IBookRepository
    {
        private readonly DataContext _context;

        public BookRepository(DataContext context) : base(context)
        {
            _context = context;
        }

        public IQueryable<Book> GetAllWithCategory()
        {
            return _context.Books
                .Include(b => b.Category)
                .AsNoTracking();
        }

        public async Task<Book> GetBookWithCategoryAsync(int id)
        {
            return await _context.Books
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public IEnumerable<SelectListItem> GetComboBoxBooks()
        {
            var books = _context.Books.ToList();

            return books.Select(b => new SelectListItem
            {
                Text = b.Title,
                Value = b.Id.ToString()
            });
        }

        public async Task<bool> HasLoansAsync(int bookId)
        {
            return await _context.Loans.AnyAsync(l => l.Book.Id == bookId);
        }

        public async Task<bool> HasReservationsAsync(int bookId)
        {
            return await _context.Reservations.AnyAsync(r => r.BookId == bookId);
        }

    }
}
