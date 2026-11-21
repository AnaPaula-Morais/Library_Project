using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin, Employee, Reader")]
public class LoansController : Controller
{
    private readonly ILoanRepository _loanRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IReaderRepository _readerRepository;
    private readonly IUserHelper _userHelper;
    private readonly IReservationRepository _reservationRepository;

    private readonly IMailHelper _mailHelper;


    public LoansController(ILoanRepository loanRepository, IBookRepository bookRepository,
        IReaderRepository readerRepository, IUserHelper userHelper, IReservationRepository reservationRepository,
        IMailHelper mailHelper)
    {
        _loanRepository = loanRepository;
        _bookRepository = bookRepository;
        _readerRepository = readerRepository;
        _userHelper = userHelper;
        _reservationRepository = reservationRepository;
        _mailHelper = mailHelper;
    }

    // GET: LOANS
    public async Task<IActionResult> Index()
    {
        var loans = _loanRepository.GetAllWithBookAndReader();

        if (User.IsInRole("Reader"))
        {
            var user = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
            if (user != null)
            {
                var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
                if(reader != null)
                {
                    loans = loans.Where(l => l.ReaderId == reader.Id);
                }
                else
                {
                    loans = loans.Where(l => false);
                }
                
            }
            else
            {
                loans = loans.Where(l => false);
            }
        }

        return View(await loans.ToListAsync());
    }

    // GET: LOANS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var loan = await _loanRepository.GetByIdAsync(id.Value);
        if (loan == null)
        {
            return NotFound();
        }

        return View(loan);
    }

    [Authorize(Roles = "Admin, Employee")]
    // GET: LOANS/Create
    public IActionResult Create()
    {
        ViewBag.BookId = _bookRepository.GetComboBoxBooks();
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        return View();
    }

    // POST: LOANS/Create
    [Authorize(Roles = "Admin, Employee")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,LoanDate,BookId,ReaderId,Returned,Fee,FeePaid")] Loan loan)
    {
        var user = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
        if (user == null)
        {
            return Challenge();
        }

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
            if (reader == null)
            {
                return NotFound();
            }

            if(reader.Status != ReaderStatus.Approved)
            {
                ModelState.AddModelError(string.Empty, "Your account is still awaiting approval by an administrator, and you cannot take out loans.");
            }

            loan.ReaderId = reader.Id; 
            ModelState.Remove("ReaderId"); 
        }

        bool hasOverdueLoans = await _loanRepository.HasUserOverdueLoansAsync(loan.ReaderId);
        if (hasOverdueLoans)
        {
            ModelState.AddModelError(string.Empty, "This patron has overdue loans and cannot borrow " +
                "any new items until their status is resolved.");
        }

        bool hasReachedLoanLimit = await _loanRepository.HasUserUnreturnedLoansAsync(loan.ReaderId, loan.BookId);
        if (hasReachedLoanLimit)
        {
            ModelState.AddModelError(string.Empty, "This patron has reached the maximum limit of active loans " +
                "for their type and cannot borrow any new items until they return some of their current loans.");
        }

        bool hasUnpaidFees = await _loanRepository.HasUnpaidFeesAsync(loan.ReaderId);
        if (hasUnpaidFees)
        {
            ModelState.AddModelError(string.Empty, "This patron has unpaid fines and cannot borrow " +
                "any new items until their fees are settled.");
        }
        if (ModelState.IsValid)
        {
            bool success = await _loanRepository.CreateLoanWithStockUpdateAsync(loan);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "The loan could not be created. The reader has reached the maximum limit " +
                "of active loans for their type, or the book is out of stock.");
        }

        ViewBag.BookId = _bookRepository.GetComboBoxBooks();

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
            ViewBag.ReaderId = new SelectList(new List<object> { reader }, "Id", "Name", reader.Id);
        }
        else
        {
            ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        }

        return View(loan);
    }

    [HttpPost]
    [Authorize(Roles = "Admin, Employee")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var loan = await _loanRepository.GetByIdAsync(id);

        if (loan == null)
        {
            return NotFound();
        }

        if (loan.Returned)
        {
            TempData["ErrorMessage"] = "This loan has already been returned.";
            return RedirectToAction(nameof(Index));
        }

        bool success = await _loanRepository.RegisterReturnAsync(id);

        if (!success)
        {
            TempData["ErrorMessage"] = "Failed to register the return.";
            return RedirectToAction(nameof(Index));
        }

        bool notificationSent =
            await _reservationRepository.NotifyNextPendingReservationAsync(loan.BookId);

        TempData["SuccessMessage"] = "Return registered successfully.";

        if (notificationSent)
        {
            TempData["SuccessMessage"] +=
                " The next reader in the reservation queue has been notified.";
        }
        else
        {
            TempData["InfoMessage"] =
                "The return was registered, but no reservation notification was sent. Check the reservation queue and email configuration.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: LOANS/Edit/5
    [Authorize(Roles = "Admin, Employee")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var loan = await _loanRepository.GetByIdAsync(id.Value);
        if (loan == null)
        {
            return NotFound();
        }

        var books = _bookRepository.GetComboBoxBooks().ToList();
        var readers = _readerRepository.GetComboBoxReaders().ToList();

        var selectedItemBook = books.FirstOrDefault(b => b.Value == loan.BookId.ToString());
        if (selectedItemBook != null)
        {
            selectedItemBook.Selected = true;
        }
        var selectedItemReader = readers.FirstOrDefault(r => r.Value == loan.ReaderId.ToString());
        if (selectedItemReader != null)
        {
            selectedItemReader.Selected = true;
        }
        ViewBag.BookId = books;
        ViewBag.ReaderId = readers;
        return View(loan);
    }

    // POST: LOANS/Edit/5
    [Authorize(Roles = "Admin, Employee")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,LoanDate,DueDate,ReturnDate,BookId,ReaderId,Returned,Fee,FeePaid")] Loan loan)
    {
        if (id != loan.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            if (loan.Returned)
            {
                DateTime today = DateTime.Today;

                if (today > loan.DueDate.Date)
                {
                    int delayDays = (today - loan.DueDate.Date).Days;
                    decimal dailyFeeRates = 0.50m;
                    loan.Fee = delayDays * dailyFeeRates;
                }
                else
                {
                    loan.Fee = 0;
                }

                //operador de atribuição de união nula
                loan.ReturnDate ??= DateTime.Today;
            }
            else
            {
                loan.Fee = 0;
                loan.ReturnDate = null;
            }

            bool success = await _loanRepository.UpdateLoanWithReturnAsync(loan);
            if (!success)
            {
                return NotFound();
            }

            if (loan.Returned)
            {
                bool notificationSent = await _reservationRepository.NotifyNextPendingReservationAsync(loan.BookId);
                if (notificationSent)
                {
                    TempData["SuccessMessage"] = "Loan updated and next pending reservation notified.";
                }
            }

            return RedirectToAction(nameof(Index));
        }

        var books = _bookRepository.GetComboBoxBooks().ToList();
        var readers = _readerRepository.GetComboBoxReaders().ToList();

        var selectedItemBook = books.FirstOrDefault(b => b.Value == loan.BookId.ToString());
        if (selectedItemBook != null) { selectedItemBook.Selected = true; }

        var selectedItemReader = readers.FirstOrDefault(r => r.Value == loan.ReaderId.ToString());
        if (selectedItemReader != null) { selectedItemReader.Selected = true; }

        ViewBag.BookId = books;
        ViewBag.ReaderId = readers;
        return View(loan);
    }

    // GET: LOANS/Delete/5
    [Authorize(Roles = "Admin, Employee")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var loan = await _loanRepository.GetByIdAsync(id.Value);
        if (loan == null)
        {
            return NotFound();
        }

        return View(loan);
    }

    // POST: LOANS/Delete/5
    [Authorize(Roles = "Admin, Employee")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var loan = await _loanRepository.GetByIdAsync(id.Value);
        if (loan != null)
        {
            var book = await _bookRepository.GetByIdAsync(loan.BookId);
            if(book != null && !loan.Returned)
            {
                book.Stock++;
                await _bookRepository.UpdateAsync(book);
            }
            await _loanRepository.DeleteAsync(loan);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> LoanExists(int id)
    {
        return await _loanRepository.ExistAsync(id);
    }

    [Authorize(Roles = "Reader")]
    public async Task<IActionResult> ReaderHistory()
    {
        var user = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
        if (user == null)
        {
            return Challenge();
        }

        var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
        if (reader == null)
        {
            return NotFound();
        }

        ViewBag.ReaderId = reader.Id;

        return View();
    }

    //public async Task CheckAndNotifyReservationAsync(int bookId)
    //{
    //    var reservation = await _reservationRepository.GetNextPendingReservationWithDetailsAsync(bookId);
    //    if (reservation != null && reservation.Reader?.User != null)
    //    {
    //        string readerEmail = reservation.Reader.User.Email;
    //        string bookTitle = reservation.Book?.Title ?? "Livro";

    //        reservation.PickupDeadline = DateTime.Now.AddDays(3);
    //        reservation.Status = ReservationStatus.Available;

    //        string subject = "Livro Reservado Disponível!";
    //        string body = $"<h1>Olá, {reservation.Reader.Name}</h1>" +
    //                      $"<p>O livro <strong>{bookTitle}</strong> que tinha reservado acabou de ficar disponível na biblioteca!</p>" +
    //                      $"<p>Pode agora proceder ao levantamento do exemplar.</p>";

    //        _mailHelper.SendMail(readerEmail, subject, body);

    //        await _reservationRepository.UpdateAsync(reservation); 
    //    }
    //}
}