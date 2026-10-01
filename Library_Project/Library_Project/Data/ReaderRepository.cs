using Library_Project.Data.Entities;
namespace Library_Project.Data
{
    public class ReaderRepository:GenericRepository<Reader>, IReaderRepository
    {
        private readonly DataContext _context;

        public ReaderRepository(DataContext context) : base(context)
        {
            _context = context;
        }
    }
}
