using System.Diagnostics;
using System.Linq.Expressions;
using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class LoanRepository : GenericRepository<Loan>, ILoanRepository
    {
        private readonly DataContext _context;

        public LoanRepository(DataContext context) : base(context)
        {
            _context = context;
        }

        public new async Task<Loan> GetByIdAsync(int id)
        {
            return await _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Reader)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public new async Task<bool> ExistAsync(int id)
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
                .ThenInclude(b => b.Category)
                .Where(l => l.Reader.Id == readerId)
                .OrderByDescending(l => l.LoanDate)
                .ToListAsync();
        }

        public async Task<bool> CreateLoanWithStockUpdateAsync(Loan loan)
        {
            var book = await _context.Books.FindAsync(loan.BookId);
            var reader = await _context.Readers.FindAsync(loan.ReaderId);

            if (book == null || book.Stock <= 0 || reader == null)
            {
                return false;
            }

            bool hasUnpaidFee = await HasUnpaidFeesAsync(loan.ReaderId);

            if (hasUnpaidFee)
            {
                return false;
            }

            var loanCount = await _context.Loans
                .Where(l => l.ReaderId == loan.ReaderId && !l.Returned)
                .CountAsync();

            int maxLimit = reader.Type switch
            {
                TypeReader.Teacher => 5,
                TypeReader.Student => 3,
                TypeReader.General => 2,
                _ => 2
            };

            if (loanCount >= maxLimit)
            {
                return false;
            }

            int days = reader.Type switch
            {
                TypeReader.Teacher => 30,
                TypeReader.Student => 15,
                TypeReader.General => 10,
                _ => 14

            };

            loan.LoanDate = DateTime.Now;
            loan.DueDate = DateTime.Now.AddDays(days);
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
            loan.ReturnDate ??= DateTime.Today;

            DateTime today = DateTime.Today;
            if(today > loan.DueDate.Date)
            {
                int delayDays = (today - loan.DueDate.Date).Days;
                decimal dailyFeeRate = 0.50m; 
                loan.Fee = delayDays * dailyFeeRate;
            }
            else
            {
                loan.Fee = 0;
            }

            if (loan.Book != null)
            {
                loan.Book.Stock += 1;
                _context.Books.Update(loan.Book);
            }

            _context.Loans.Update(loan);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateLoanWithReturnAsync(Loan loan)
        {
            var loanInDb = await _context.Loans
                .Include(l => l.Book)
                .FirstOrDefaultAsync(l => l.Id == loan.Id);

            if (loanInDb == null) return false;

            if (loan.Returned && !loanInDb.Returned)
            {
                if (loanInDb.Book != null)
                {
                    loanInDb.Book.Stock += 1;
                }
            }

            loanInDb.LoanDate = loan.LoanDate;
            loanInDb.DueDate = loan.DueDate;
            loanInDb.ReturnDate = loan.ReturnDate;
            loanInDb.Returned = loan.Returned;
            loanInDb.Fee = loan.Fee;
            loanInDb.FeePaid = loan.FeePaid;
            loanInDb.BookId = loan.BookId;
            loanInDb.ReaderId = loan.ReaderId;

            _context.Loans.Update(loanInDb);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> HasUserOverdueLoansAsync(int readerId)
        {
            return await _context.Loans
                .AnyAsync(l => l.ReaderId == readerId && !l.Returned
                && l.DueDate < DateTime.Today);
        }

        public async Task<bool> HasUserUnreturnedLoansAsync(int readerId, int bookId)
        {
            return await _context.Loans
                .AnyAsync(l => l.ReaderId == readerId && l.BookId == bookId && !l.Returned);
        }

        public async Task<bool> HasUnpaidFeesAsync(int readerId)
        {
            return await _context.Loans
                .AnyAsync(l => l.ReaderId == readerId && l.Fee > 0 && !l.FeePaid);
        }
    }
}
