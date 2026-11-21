using Library_Project.Data.Entities;

namespace Library_Project.Data
{
    public interface IReservationRepository
    {
        Task<bool> HasUserReachedReservationLimitAsync(int readerId);
        Task<Reservation> GetNextPendingReservationWithDetailsAsync(int bookId);
        Task<Reservation> GetByIdWithDetailsAsync(int id);
        Task<IEnumerable<Reservation>> GetAllWithDetailsAsync();
        Task<Reservation> getByIdAsync(int id);
        Task CreateAsync(Reservation reservation);
        Task UpdateAsync(Reservation reservation);
        Task DeleteAsync(Reservation reservation);
        Task<bool> ExistsAsync(int id);
        Task<bool> CancelreservationAsync(int reservationId, int? readerId, bool isStaff);
        Task<bool> NotifyNextPendingReservationAsync(int bookId);
        Task ExpireOverdueReservationsAsync();
    }
}
