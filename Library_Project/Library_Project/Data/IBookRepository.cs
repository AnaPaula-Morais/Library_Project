using Library_Project.Data.Entities;

namespace Library_Project.Data
{
    public interface IBookRepository: IGenericRepository<Book>
    {
        Task<Book> GetBookWithCategoryAsync(int id);

        IQueryable<Book> GetAllWithCategory();
    }
}
