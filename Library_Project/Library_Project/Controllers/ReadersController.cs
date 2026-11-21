
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Library_Project.Data.Entities;
using Library_Project.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Library_Project.Data.Enums;

[Authorize(Roles = "Admin,Employee, Reader")]
public class ReadersController : Controller
{
    private readonly IReaderRepository _readerRepository;
    private readonly DataContext _context;

    public ReadersController(IReaderRepository readerRepository, DataContext context)
    {
        _readerRepository = readerRepository;
        _context = context;
    }

    // GET: READERS
    public async Task<IActionResult> Index()    
    {
        return View(await _readerRepository.GetAll().OrderBy(r => r.Name).ToListAsync());
    }

    // GET: READERS/PendingApproval
    [Authorize(Roles = "Admin, Employee")]
    public async Task<IActionResult> PendingApproval()
    {
        var pendingReaders = await _readerRepository.GetAll()
            .Where(r => r.Status != ReaderStatus.Approved)
            .OrderBy(r => r.Name)
            .ToListAsync();

        return View(pendingReaders);
    }

    //POST: READERS/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Employee")]
    public async Task<IActionResult> Approve(int id)
    {
        var reader = await _readerRepository.GetByIdAsync(id);
        if (reader == null)
        {
            return NotFound();
        }

        reader.Status = ReaderStatus.Approved;
        await _readerRepository.UpdateAsync(reader);
        await _readerRepository.SaveAllAsync();

        TempData["Success"] = $"Reader {reader.Name} approved successfully!";

        return RedirectToAction(nameof(PendingApproval));
    }
    // GET: READERS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reader = await _readerRepository.GetByIdAsync(id.Value);
        if (reader == null)
        {
            return NotFound();
        }

        return View(reader);
    }

    // GET: READERS/Create
    public IActionResult Create()
    {
        PopulateTypeReaderViewBag();
        return View();
    }

    // POST: READERS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Contact,EmailAddress,Type")] Reader reader)
    {
        if (ModelState.IsValid)
        {
            reader.Status = ReaderStatus.Registered;
            await _readerRepository.CreateAsync(reader);
            return RedirectToAction(nameof(Index));
        }
        PopulateTypeReaderViewBag();
        return View(reader);
    }

    private void PopulateTypeReaderViewBag()
    {
        ViewBag.TypeReader = Enum.GetValues(typeof(TypeReader))
            .Cast<TypeReader>()
            .Select(t => new SelectListItem
            {
                Value = t.ToString(),
                Text = t.ToString()
            })
            .ToList();
    }

    // GET: READERS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reader = await _readerRepository.GetByIdAsync(id.Value);
        if (reader == null)
        {
            return NotFound();
        }
        PopulateTypeReaderViewBag();
        return View(reader);
    }

    // POST: READERS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Name,Contact,EmailAddress,Type")] Reader reader)
    {
        if (id != reader.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existingReader = await _readerRepository.GetByIdAsync(id.Value);
                if(existingReader != null)
                {
                    existingReader.Name = reader.Name;
                    existingReader.Contact = reader.Contact;
                    existingReader.EmailAddress = reader.EmailAddress;
                    existingReader.Type = reader.Type;

                    await _readerRepository.UpdateAsync(existingReader);
                    await _readerRepository.SaveAllAsync();
                }
                
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ReaderExists(reader.Id))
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
        PopulateTypeReaderViewBag();
        return View(reader);
    }

    // GET: READERS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reader = await _readerRepository.GetByIdAsync(id.Value);
        if (reader == null)
        {
            return NotFound();
        }

        return View(reader);
    }

    // POST: READERS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var reader = await _readerRepository.GetByIdAsync(id.Value);
        if (reader == null)
        {
            return NotFound();
        }

        bool hasActiveLoans = await _context.Loans
            .AnyAsync(l => l.ReaderId == id && !l.Returned);

        if (hasActiveLoans)
        {
            TempData["Error"] = "This reader cannot be deleted because they have active loans!";
            return RedirectToAction(nameof(Index));
        }

        await _readerRepository.DeleteAsync(reader);
        await _readerRepository.SaveAllAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ReaderExists(int? id)
    {
        return _readerRepository.GetAll().Any(r => r.Id == id);
    }
}
