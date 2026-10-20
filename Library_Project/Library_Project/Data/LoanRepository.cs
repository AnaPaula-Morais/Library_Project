using Library_Project.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class LoanRepository: GenericRepository<Loan>, ILoanRepository
    {
        private readonly DataContext _context;

        public LoanRepository(DataContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Loan> GetByIdAsync(int id)
        {
            return await _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Reader)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<bool> ExistAsync(int id)
        {
            return await _context.Loans.AnyAsync(l => l.Id == id);
        }

        public IQueryable<Loan> GetAllWithBookAndReader()
        {
            return _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Reader)
                .AsNoTracking();
        }

        public async Task<IEnumerable<Loan>> GetByReaderIdAsync(int readerId)
        {
            return await _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Reader)
                .Where(l => l.Reader.Id == readerId)
                .ToListAsync();
        }

        public async Task<bool> CreateLoanWithStockUpdateAsync(Loan loan)
        {
            var book = await _context.Books.FindAsync(loan.BookId);

            if (book == null || book.Stock <= 0)
            {
                return false;
            }

            loan.LoanDate = DateTime.Now;
            loan.Returned = false;

            book.Stock -= 1;
            
            _context.Books.Update(book);

            await _context.Loans.AddAsync(loan);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RegisterReturnAsync(int loanId)
        {
            var loan = await _context.Loans
                .Include(l => l.Book)
                .FirstOrDefaultAsync(l => l.Id == loanId);

            if (loan == null || loan.Returned)
            {
                return false;
            }
            loan.Returned = true;

            if (loan.Book != null)
            {
                loan.Book.Stock += 1;
                _context.Books.Update(loan.Book);
            }
            _context.Loans.Update(loan);
            return true;
        }

    }
    
}
