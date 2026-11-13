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
                .Where(r => r.ReaderId == readerId && !r.isReturned)
                .CountAsync();
            const int maxReservationsAllowed = 2;

            return activeReservationsCount >= maxReservationsAllowed;
        }
    }
}
