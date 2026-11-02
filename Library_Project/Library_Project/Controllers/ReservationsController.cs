
using Library_Project.Data;
using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin, Employee, Reader")]
public class ReservationsController : Controller
{
    private readonly DataContext _context;
    private readonly IBookRepository _bookRepository;

    public ReservationsController(DataContext context, IBookRepository bookRepository)
    {
        _context = context;
        _bookRepository = bookRepository;
    }

    // GET: RESERVATIONS
    public async Task<IActionResult> Index()    
    {
        var reservations = await _context.Reservations
            .Include(r => r.Reader)
            .Include(b => b.Book)
            .ToListAsync();
        return View(reservations);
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
        var unavailableBooks = await _context.Books
            .Where(b => b.Stock <= 0)
            .Select(b => new { b.Id, b.Title })
            .ToListAsync();

        ViewBag.BookId = new SelectList(unavailableBooks, "Id", "Title");
        ViewBag.ReaderId = new SelectList(_context.Readers, "Id", "Name");

        var reservation = new Reservation
        {
            ReservationDate = DateTime.Now,
            isReturned = false
        };
        return View(reservation);
    }

    // POST: RESERVATIONS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Reader,ReaderId,Book,BookId,isReturned,ReservationDate")] Reservation reservation)
    {
        var book = await _bookRepository.GetByIdAsync(reservation.BookId);

        if(book == null)
        {
            return NotFound();
        }

        if(book.Stock > 0)
        {
            ModelState.AddModelError(string.Empty, "This book still has copies available for loan, so it cannot be reserved.");
        }

        int maxActiveReservations = 2;
        int activeReservationsCount = await _context.Reservations
            .CountAsync(r => r.ReaderId == reservation.ReaderId && !r.isReturned);

        if(activeReservationsCount >= maxActiveReservations)
        {
            ModelState.AddModelError(string.Empty, $"This reader has reached the maximum limit of " +
                $"{maxActiveReservations} active reservations.");
        }

        if (ModelState.IsValid)
        {
            reservation.ReservationDate = DateTime.Now;
            reservation.isReturned = false;

            await _context.AddAsync(reservation);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        var unavailableBooks = await _context.Books
            .Where(b => b.Stock <= 0)
            .Select(b => new { b.Id, b.Title })
            .ToListAsync();

        ViewBag.BookId = new SelectList(_context.Books, "Value", "Text", reservation.BookId);
        ViewBag.ReaderId = new SelectList(_context.Readers, "Value", "Text", reservation.ReaderId);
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
