namespace Library_Project.Data
{
    public interface IReservationRepository
    {
        Task<bool> HasUserReachedReservationLimitAsync(int readerId);
    }
}
