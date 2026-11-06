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
            var listReaders = _context.Readers
                .Select(r => new {r.Id, r.Name, r.Type })
                .AsEnumerable()
                .Select(r => new SelectListItem
                {
                    Text = $"{r.Name} ({r.Type})",
                    Value = r.Id.ToString()
                }).OrderBy(r => r.Text).ToList();

            listReaders.Insert(0, new SelectListItem
            {
                Text = "[Select a reader...]",
                Value = "0"
            });

            return listReaders;
        }

        public async Task<Reader> GetReaderByUserIdAsync(string userId)
        {
            return await _context.Readers
                .FirstOrDefaultAsync(r => r.UserId == userId);
        }
    }
}
