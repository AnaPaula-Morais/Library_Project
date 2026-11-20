using Library_Project.Data.Entities;

namespace Library_Project.Data
{
    public interface ILoanRepository:IGenericRepository<Loan>
    {
        Task<Loan> GetByIdAsync(int id);
        Task<bool> ExistAsync(int id);
        IQueryable<Loan> GetAllWithBookAndReader();
        Task<IEnumerable<Loan>> GetByReaderIdAsync(int readerId);

        Task<bool> CreateLoanWithStockUpdateAsync(Loan loan);
        Task<bool> RegisterReturnAsync(int loanId);

        Task<bool> UpdateLoanWithReturnAsync(Loan loan);

        Task<bool> HasUserOverdueLoansAsync(int readerId);

        Task<bool> HasUserUnreturnedLoansAsync(int readerId, int bookId);

        Task<bool> HasUnpaidFeesAsync(int readerId);

    }
}
