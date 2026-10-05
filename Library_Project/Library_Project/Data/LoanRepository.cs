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

    }
    
}
