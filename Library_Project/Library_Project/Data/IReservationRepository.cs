using Library_Project.Data.Entities;

namespace Library_Project.Data
{
    public interface IReservationRepository
    {
        Task<bool> HasUserReachedReservationLimitAsync(int readerId);
        Task<Reservation> GetNextPendingReservationWithDetailsAsync(int bookId);
        Task UpdateAsync(Reservation reservation);
    }
}
