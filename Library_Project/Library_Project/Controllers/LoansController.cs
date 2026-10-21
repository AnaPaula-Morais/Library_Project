using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Library_Project.Data.Entities;
using Library_Project.Data;

public class LoansController : Controller
{
    private readonly ILoanRepository _loanRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IReaderRepository _readerRepository;

    public LoansController(ILoanRepository loanRepository, IBookRepository bookRepository,
        IReaderRepository readerRepository)
    {
        _loanRepository = loanRepository;
        _bookRepository = bookRepository;
        _readerRepository = readerRepository;
    }

    // GET: LOANS
    public async Task<IActionResult> Index()
    {
        var loans = _loanRepository.GetAllWithBookAndReader();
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

    // GET: LOANS/Create
    public IActionResult Create()
    {
        ViewBag.BookId = _bookRepository.GetComboBoxBooks();
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        return View();
    }

    // POST: LOANS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,LoanDate,BookId,ReaderId,Returned,Fee,FeePaid")] Loan loan)
    {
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
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        return View(loan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        bool success = await _loanRepository.RegisterReturnAsync(id);
        if (!success)
        {
            TempData["ErrorMessage"] = "Failed to register return. The loan may not exist or has already been returned.";
        }
        else
        {
            TempData["SuccessMessage"] = "Return registered successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: LOANS/Edit/5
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
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,LoanDate,ReturnPeriod,BookId,ReaderId,Returned,Fee,FeePaid")] Loan loan)
    {
        if (id != loan.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            if (loan.Returned)
            {
                DateTime dueDate = loan.LoanDate.AddDays(loan.ReturnPeriod);
                DateTime today = DateTime.Today;

                if(today > dueDate.Date)
                {
                    int dalayDays = (today - dueDate.Date).Days;
                    decimal dailyFeeRates = 0.50m;
                    loan.Fee = dalayDays * dailyFeeRates;
                }
                else
                {
                    loan.Fee = 0;
                }
            }
            try
            {
                await _loanRepository.UpdateAsync(loan);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await LoanExists(loan.Id))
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
        ViewBag.BookId = _bookRepository.GetComboBoxBooks();
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        return View(loan);
    }

    // GET: LOANS/Delete/5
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
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var loan = await _loanRepository.GetByIdAsync(id.Value);
        if (loan != null)
        {
            await _loanRepository.DeleteAsync(loan);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> LoanExists(int id)
    {
        return await _loanRepository.ExistAsync(id);
    }
}