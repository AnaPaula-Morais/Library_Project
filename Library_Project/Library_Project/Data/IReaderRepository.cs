using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Library_Project.Data
{
    public interface IReaderRepository:IGenericRepository<Reader>
    {
        IEnumerable<SelectListItem> GetComboBoxReaders();

        Task<Reader> GetReaderByUserIdAsync(string userId);
    }
}
