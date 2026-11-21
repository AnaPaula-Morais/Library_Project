using System.Diagnostics;
using Library_Project.Data;
using Library_Project.Data.Enums;
using Library_Project.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library_Project.Controllers
{
    public class HomeController : Controller
    {
        private readonly DataContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly ILoanRepository _loanRepository;

        public HomeController(DataContext context, ILogger<HomeController> logger, ILoanRepository loanRepository)
        {
            _context = context;
            _logger = logger;
            _loanRepository = loanRepository;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(string searchString)
        {
            ViewData["CurrentFilter"] = searchString;
            var booksQuery =  _context.Books
                .Include(b => b.Category)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                booksQuery = booksQuery.Where(b => 
                b.Title.Contains(searchString) ||
                b.Author.Contains(searchString) ||
                b.Publisher.Contains(searchString) ||
                b.Category.Name.Contains(searchString)
                );
            }

            var books = await booksQuery.ToListAsync();
            List<AvailableReservationAlertViewModel> readerAlerts = new List<AvailableReservationAlertViewModel>();

            if (User.Identity.IsAuthenticated == true && User.IsInRole("Reader"))
            {
                ViewBag.Layout = "_Layout";
                readerAlerts = await GetReaderAvailableAlertsAsync(User.Identity.Name);
            }
            else if (User.Identity.IsAuthenticated == true && (User.IsInRole("Admin") || User.IsInRole("Employee")))
            {
                ViewBag.Layout = "_Layout";
            }
            else
            {
                ViewBag.Layout = "_PublicLayout";
            }

            ViewBag.ReaderAvailableAlerts = readerAlerts;

            return View(books);
        }

        private async Task<List<AvailableReservationAlertViewModel>> GetReaderAvailableAlertsAsync(string? userEmail)
        {
            var alerts = new List<AvailableReservationAlertViewModel>();

            if (string.IsNullOrWhiteSpace(userEmail))
            {
                return alerts;
            }

            var now = DateTime.Now;

            alerts = await _context.Reservations
                .Include(r => r.Book)
                .Include(r => r.Reader)
                    .ThenInclude(rd => rd.User)
                .Where(r => r.Reader != null
                         && r.Reader.User != null
                         && r.Reader.User.Email == userEmail
                         && r.Status == ReservationStatus.Available
                         && (!r.PickupDeadline.HasValue || r.PickupDeadline.Value >= now))
                .OrderBy(r => r.PickupDeadline)
                .Select(r => new AvailableReservationAlertViewModel
                {
                    Reservation = r.Id,
                    BookTitle = r.Book != null ? r.Book.Title : "Book",
                    PickupDeadline = r.PickupDeadline
                })
                .ToListAsync();

            return alerts;
        }

        [Authorize(Roles = "Admin, Employee")]
        public async Task<IActionResult> Dashboard()
        {
            var alerts = new List<string>();

            var pendingReaders = await _context.Readers
                .Include(r => r.User)
                .Where(r => r.Status == ReaderStatus.Registered)
                .OrderBy(r => r.Id)
                .ToListAsync();

            foreach (var reader in pendingReaders)
            {
                var readerName = !string.IsNullOrWhiteSpace(reader.Name)
                    ? reader.Name
                    : $"{reader.User?.FirstName} {reader.User?.LastName}".Trim();

                var emailInfo = !string.IsNullOrWhiteSpace(reader.User?.Email)
                    ? $" ({reader.User.Email})"
                    : string.Empty;

                alerts.Add($"New Reader Pending Approval: <strong>{readerName}</strong>{emailInfo} — waiting for admin approval.");
            }

            var pendingReservations = await _context.Reservations
                .Include(r => r.Book)
                .Include(r => r.Reader)
                .Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Available)
                .OrderBy(r => r.ReservationDate)
                .Take(5)
                .ToListAsync();

            foreach (var reservation in pendingReservations)
            {
                alerts.Add($"Pending Reservation: {reservation.Book?.Title} reserved by {reservation.Reader?.Name} on {reservation.ReservationDate.ToShortDateString()}");
            }

            var overdueLoans = await _loanRepository.GetAllWithBookAndReader()
                .Where(l => !l.Returned && l.DueDate < DateTime.Now)
                .ToListAsync();

            foreach (var loan in overdueLoans)
            {
                alerts.Add($"Overdue Loan: {loan.Book?.Title} borrowed by {loan.Reader?.Name} was due on {loan.DueDate.ToShortDateString()}");
            }

            ViewBag.PendingReadersCount = pendingReaders.Count;
            ViewBag.SystemAlerts = alerts;

            int nextEventId = 1;

            var reservationItems = await _context.Reservations
                .Include(r => r.Book)
                .Include(r => r.Reader)
                .ToListAsync();

            var reservations = reservationItems.Select(r => new ScheduleAppointmentViewModel
            {
                Id = nextEventId++,
                Subject = "Reserva: " + (r.Book != null ? r.Book.Title : "Livro") + " - " + (r.Reader != null ? r.Reader.Name : "Leitor"),
                StartTime = r.ReservationDate,
                EndTime = r.ReservationDate.AddHours(2),
                IsAllDay = false
            }).ToList();

            var loans = await _loanRepository.GetAllWithBookAndReader().ToListAsync();
            var loanViewModels = new List<ScheduleAppointmentViewModel>();

            foreach (var l in loans)
            {
                loanViewModels.Add(new ScheduleAppointmentViewModel
                {
                    Id = nextEventId++,
                    Subject = $"Loan: {(l.Book != null ? l.Book.Title : "Book")} - {(l.Reader != null ? l.Reader.Name : "Reader")}",
                    StartTime = l.LoanDate,
                    EndTime = l.LoanDate.AddHours(1),
                    IsAllDay = false
                });

                if (l.DueDate != default)
                {
                    loanViewModels.Add(new ScheduleAppointmentViewModel
                    {
                        Id = nextEventId++,
                        Subject = l.Returned ? $"Return: {l.Book?.Title} - {l.Reader?.Name}" : $"⚠️ Due Date: {l.Book?.Title} - {l.Reader?.Name}",
                        StartTime = l.DueDate,
                        EndTime = l.DueDate.AddHours(1),
                        IsAllDay = false
                    });
                }
            }

            var allEvents = reservations.Concat(loanViewModels).ToList();

            return View(allEvents);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [Route("error/404")]
        public IActionResult Error404()
        {
            return View();
        }

        public async Task<IActionResult> Details(int id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }


    }
}
