using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace Library_Project.Data
{
    public class ReaderRepository:GenericRepository<Reader>, IReaderRepository
    {
        private readonly DataContext _context;

        public ReaderRepository(DataContext context) : base(context)
        {
            _context = context;
        }

        

        public IEnumerable<SelectListItem> GetComboBoxReaders()
        {
            var readers = _context.Readers.ToList();

            return readers.Select(r => new SelectListItem
            {
                Text = r.Name,
                Value = r.Id.ToString()
            });
        }
    }
}
