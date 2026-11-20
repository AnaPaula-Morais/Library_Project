using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class ReservationRepository : IReservationRepository
    {
        private readonly DataContext _context;
        public ReservationRepository(DataContext context)
        {
            _context = context;
        }
        public async Task<bool> HasUserReachedReservationLimitAsync(int readerId)
        {
            int activeReservationsCount = await _context.Reservations
                .Where(r => r.ReaderId == readerId && (r.Status == ReservationStatus.Pending || 
                        r.Status == ReservationStatus.Available))
                .CountAsync();
            const int maxReservationsAllowed = 2;

            return activeReservationsCount >= maxReservationsAllowed;
        }

        public async Task<Reservation> GetNextPendingReservationWithDetailsAsync(int bookId)
        {
            return await _context.Reservations
            .Include(r => r.Reader)
            .ThenInclude(rd => rd.User)
            .Include(r => r.Book)
            .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Pending)
            .OrderBy(r => r.ReservationDate)
            .FirstOrDefaultAsync();
        }

        public async Task UpdateAsync(Reservation reservation)
        {
             _context.Reservations.Update(reservation);
            await _context.SaveChangesAsync();
        }
    }
}
