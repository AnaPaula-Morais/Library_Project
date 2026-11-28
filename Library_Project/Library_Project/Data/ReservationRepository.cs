using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Data
{
    public class ReservationRepository : IReservationRepository
    {
        private readonly DataContext _context;
        private readonly IMailHelper _mailHelper;

        public ReservationRepository(DataContext context, IMailHelper mailHelper)
        {
            _context = context;
            _mailHelper = mailHelper;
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

        //busca a reserva pendente mais antiga de um livro específico, já
        //trazendo os dados relacionados do leitor.
        //Identifica quem é o próximo leitor a ser notificado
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

        public async Task<Reservation> GetByIdWithDetailsAsync(int id)
        {
            return await _context.Reservations
                .Include(r => r.Reader)
                    .ThenInclude(rd => rd.User)
                .Include(r => r.Book)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<Reservation>> GetAllWithDetailsAsync()
        {
            return await _context.Reservations
                .Include(r => r.Reader)
                .Include(r => r.Book)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Reservation> getByIdAsync(int id)
        {
            return await _context.Reservations.FindAsync(id);
        }

        public async Task CreateAsync(Reservation reservation)
        {
            await _context.Reservations.AddAsync(reservation);
            await _context.SaveChangesAsync();
        }
        public async Task UpdateAsync(Reservation reservation)
        {
             _context.Reservations.Update(reservation);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Reservation reservation)
        {
            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Reservations.AnyAsync(e => e.Id == id);
        }

        public async Task<bool> CancelreservationAsync(int reservationId, int? readerId, bool isStaff)
        {
            var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId);
            if(reservation == null)
            {
                return false;
            }

            if(!isStaff && (!readerId.HasValue || reservation.ReaderId != readerId.Value))
            {
                return false;
            }

            if(reservation.Status != ReservationStatus.Pending && reservation.Status != ReservationStatus.Available)
            {
                return false;
            }

            reservation.Status = ReservationStatus.Cancelled;
            _context.Reservations.Update(reservation);
            await _context.SaveChangesAsync();
            return true;
        }
        //Este método localiza a próxima reserva pendente de um livro, envia um email
        //a notificar o leitor de que o exemplar ficou disponível
        //e se o envio tiver sucesso, atualiza a reserva para available
        public async Task<bool> NotifyNextPendingReservationAsync(int bookId)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Reader)
                    .ThenInclude(rd => rd.User)
                .Include(r => r.Book)
                .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Pending)
                .OrderBy(r => r.ReservationDate)
                .FirstOrDefaultAsync();

            if (reservation == null)
            {
                return false;
            }

            //obtenção e montagem do email
            string readerEmail = reservation.Reader?.User?.Email ?? reservation.Reader?.EmailAddress;
            if (string.IsNullOrWhiteSpace(readerEmail))
            {
                return false;
            }

            string bookTitle = reservation.Book?.Title ?? "Book";
            string readerName = reservation.Reader?.Name ?? "Reader";

            string subject = "Reserved Book Available!";
            string body = $"<h1>Hello, {readerName}</h1>" +
                          $"<p>The book <strong>{bookTitle}</strong> you had reserved has just become available in the library!</p>" +
                          $"<p>You have up to <strong>3 days</strong> to pick up the item.</p>";

            //envio do email e atualização da reserva
            var response = _mailHelper.SendMail(readerEmail, subject, body);

            if (response != null && response.IsSuccess)
            {
                reservation.PickupDeadline = DateTime.Now.AddDays(3);
                reservation.Status = ReservationStatus.Available;

                _context.Reservations.Update(reservation);
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        //varre a base de dados a procura de reservas que ja passaram do prazo de levantamento
        //marca-as como expiradas e em seguinda notifica o leitor pendente
        public async Task ExpireOverdueReservationsAsync()
        {
            DateTime now = DateTime.Now;

            var expiredReservations = await _context.Reservations
                .Where(r => r.Status == ReservationStatus.Available &&
                            r.PickupDeadline.HasValue &&
                            r.PickupDeadline.Value < now)
                .ToListAsync();

            if (!expiredReservations.Any())
            {
                return;
            }

            var affectedBookIds = expiredReservations
                .Select(r => r.BookId)
                .Distinct()
                .ToList();

            foreach (var reservation in expiredReservations)
            {
                reservation.Status = ReservationStatus.Expired;
            }

            _context.Reservations.UpdateRange(expiredReservations);
            await _context.SaveChangesAsync();

            foreach (var bookId in affectedBookIds)
            {
                await NotifyNextPendingReservationAsync(bookId);
            }
        }
    }
}
