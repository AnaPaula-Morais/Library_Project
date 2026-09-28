using Library_Project.Data.Entities;

namespace Library_Project.Data
{
    public interface IRepository
    {
        void AddBook(Book book);
        bool BookExists(int id);
        Book GetBook(int id);
        IEnumerable<Book> GetBooks();
        void RemoveBook(Book book);
        Task<bool> SaveAllAsync();
        void UpdataBook(Book book);

        IEnumerable<Category> GetCategories();
    }
}