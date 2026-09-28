
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Library_Project.Data.Entities;
using Library_Project.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

public class BooksController : Controller
{
    private readonly IRepository _repository;
    public BooksController(IRepository repository)
    {
        _repository = repository;
    }

    // GET: BOOKS
    public IActionResult Index()    
    {
        return View(_repository.GetBooks());
    }

    // GET: BOOKS/Details/5
    public IActionResult Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = _repository.GetBook(id.Value);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // GET: BOOKS/Create
    public IActionResult Create()
    {
        ViewBag.CategoryId = new SelectList(_repository.GetCategories(), "Id", "Name");
        return View();
    }

    // POST: BOOKS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Title,Author,Publisher,YearOfPublication,CategoryId,Stock")] Book book)
    {
        ModelState.Remove("Category");
        if (ModelState.IsValid)
        {
            _repository.AddBook(book);
            await _repository.SaveAllAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewBag.CategoryId = new SelectList(_repository.GetCategories(), "Id", "Name", book.CategoryId);
        return View(book);
    }

    // GET: BOOKS/Edit/5
    public IActionResult Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        //ver na tabela se o id existe
        var book = _repository.GetBook(id.Value);
        if (book == null)
        {
            return NotFound();
        }
        ViewBag.CategoryId = new SelectList(_repository.GetCategories(), "Id", "Name", book.CategoryId);
        return View(book);
    }

    // POST: BOOKS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Title,Author,Publisher,YearOfPublication,CategoryId,Stock")] Book book)
    {
        if (id != book.Id)
        {
            return NotFound();
        }

        ModelState.Remove("Category");
        if (ModelState.IsValid)
        {
            try
            {
                _repository.UpdataBook(book);
                await _repository.SaveAllAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_repository.BookExists(book.Id))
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
        ViewBag.CategoryId = new SelectList(_repository.GetCategories(), "Id", "Name", book.CategoryId);
        return View(book);
    }

    // GET: BOOKS/Delete/5
    public IActionResult Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = _repository.GetBook(id.Value);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = _repository.GetBook(id);
        if (book != null)
        {
            _repository.RemoveBook(book);
        }

        await _repository.SaveAllAsync();
        return RedirectToAction(nameof(Index));
    }
}
