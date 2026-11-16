
using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin, Employee, Reader")]
public class ReservationsController : Controller
{
    private readonly DataContext _context;
    private readonly IBookRepository _bookRepository;
    private readonly IUserHelper _userHelper;
    private readonly IReaderRepository _readerRepository;

    public ReservationsController(DataContext context, IBookRepository bookRepository, IUserHelper userHelper,
        IReaderRepository readerRepository)
    {
        _context = context;
        _bookRepository = bookRepository;
        _userHelper = userHelper;
        _readerRepository = readerRepository;
    }

    // GET: RESERVATIONS
    public async Task<IActionResult> Index()
    {
        var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);

        var reservations = _context.Reservations
            .Include(r => r.Reader)
            .Include(b => b.Book)
            .AsQueryable();

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);
            if (reader != null)
            {
                reservations = reservations.Where(r => r.ReaderId == reader.Id);

            }
            else
            {
                reservations = reservations.Where(r => false);
            }
        }
        return View(await reservations.ToListAsync());
    }
    // GET: RESERVATIONS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .Include(r => r.Reader)
            .Include(b => b.Book)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // GET: RESERVATIONS/Create
    public async Task<IActionResult> Create()
    {
        var user = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
        if(user == null)
        { 
            return Challenge();
        }
        var unavailableBooks = await _context.Books
            .Where(b => b.Stock <= 0)
            .Select(b => new { b.Id, b.Title })
            .ToListAsync();

        ViewBag.BookId = new SelectList(unavailableBooks, "Id", "Title");
        

        var reservation = new Reservation
        {
            ReservationDate = DateTime.Now,
            Status = ReservationStatus.Pending
        };

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
            if (reader == null)
            {
                return NotFound();
            }

            reservation.ReaderId = reader.Id;
        }
        else
        {
            ViewBag.ReaderId = new SelectList(_context.Readers, "Id", "Name");
        }
        return View(reservation);
    }

    // POST: RESERVATIONS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,ReaderId,BookId,isReturned,ReservationDate")] Reservation reservation)
    {
        var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);
            if (reader == null)
            {
                return NotFound();
            }

            if(reader.Status != ReaderStatus.Approved)
            {
                ModelState.AddModelError(string.Empty, "Your account is still awaiting approval by an administrator, and you cannot make reservations.");
            }
            reservation.ReaderId = reader.Id; 
        }

        var book = await _bookRepository.GetByIdAsync(reservation.BookId);

        if (book == null)
        {
            return NotFound();
        }

        if (book.Stock > 0)
        {
            ModelState.AddModelError(string.Empty, "This book still has copies available for loan, so it cannot be reserved.");
        }

        int maxActiveReservations = 2;
        int activeReservationsCount = await _context.Reservations
            .CountAsync(r => r.ReaderId == reservation.ReaderId && (r.Status == ReservationStatus.Pending 
            || r.Status == ReservationStatus.Available));

        if (activeReservationsCount >= maxActiveReservations)
        {
            ModelState.AddModelError(string.Empty, $"This reader has reached the maximum limit of " +
                $"{maxActiveReservations} active reservations.");
        }

        if (ModelState.IsValid)
        {
            reservation.ReservationDate = DateTime.Now;
            reservation.Status = ReservationStatus.Pending;

            await _context.AddAsync(reservation);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewBag.BookId = new SelectList(_context.Books, "Id", "Title", reservation.BookId);

        if (!User.IsInRole("Reader"))
        {
            ViewBag.ReaderId = new SelectList(_context.Readers, "Id", "Name", reservation.ReaderId);
        }

        return View(reservation);
    }

    // GET: RESERVATIONS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations.FindAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        ViewBag.BookId = new SelectList(_context.Books, "Id", "Title", reservation.BookId);
        ViewBag.ReaderId = new SelectList(_context.Readers, "Id", "Name", reservation.ReaderId);
        return View(reservation);
    }

    // POST: RESERVATIONS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Reader,ReaderId,Book,BookId,isReturned,ReservationDate")] Reservation reservation)
    {
        if (id != reservation.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(reservation);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ReservationExists(reservation.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(reservation);
    }

    // GET: RESERVATIONS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .Include(r => r.Reader)
            .Include(b => b.Book)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // POST: RESERVATIONS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var reservation = await _context.Reservations.FindAsync(id);
        if (reservation != null)
        {
            _context.Reservations.Remove(reservation);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ReservationExists(int? id)
    {
        return _context.Reservations.Any(e => e.Id == id);
    }
}
