using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Library_Project.Data
{
    public interface IBookRepository: IGenericRepository<Book>
    {
        Task<Book> GetBookWithCategoryAsync(int id);

        IQueryable<Book> GetAllWithCategory();

        IEnumerable<SelectListItem> GetComboBoxBooks();

        Task<bool> HasLoansAsync(int bookId);

        Task<bool> HasReservationsAsync(int bookId);

    }
}
