
using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class BooksController : Controller
{
    private readonly IBookRepository _bookRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUserHelper _userHelper;
    private readonly IImageHelper _imageHelper;

    public BooksController(IBookRepository bookRepository, ICategoryRepository categoryRepository,
        IUserHelper userHelper, IImageHelper imageHelper)
    {
        _bookRepository = bookRepository;
        _categoryRepository = categoryRepository;
        _userHelper = userHelper;
        _imageHelper = imageHelper;
    }

    [AllowAnonymous]
    // GET: BOOKS
    public async Task<IActionResult> Index(string searchString)
    {
        //Guarda o valor da variável searchString no dicionário ViewData com a chave CurrentFilter, permitindo
        //enviar o termo pesquisado do controlador para a view.
        ViewData["CurrentFilter"] = searchString;
        var booksQuery = _bookRepository.GetAllWithCategory();
         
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
        return View(books);
    }

    [AllowAnonymous]
    // GET: BOOKS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        var book = await _bookRepository.GetBookWithCategoryAsync(id.Value);
        if (book == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        return View(book);
    }

    [Authorize(Roles = "Admin, Employee")]
    // GET: BOOKS/Create
    public IActionResult Create()
    {
        ViewBag.CategoryId = _categoryRepository.GetComboBoxCategories();
        return View();
    }

    // POST: BOOKS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin, Employee")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Title,Author,Publisher,YearOfPublication,CategoryId,Stock,ImageUrl,ImageFile")] Book book)
    {
        ModelState.Remove("Category");
        if (ModelState.IsValid)
        {
            if (book.ImageFile != null)
            {
                book.ImageUrl = await _imageHelper.UploadImageAsync(book.ImageFile, "books");
            }

            book.User = await _userHelper.GetUserByEmailAsync(this.User.Identity.Name);
            await _bookRepository.CreateAsync(book);
            return RedirectToAction(nameof(Index));
        }
        ViewBag.CategoryId = _categoryRepository.GetComboBoxCategories();
        return View(book);
    }

    [Authorize(Roles = "Admin, Employee")]
    // GET: BOOKS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        //ver na tabela se o id existe
        var book = await _bookRepository.GetByIdAsync(id.Value);
        if (book == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        var categories = _categoryRepository.GetComboBoxCategories().ToList();
        var selectedItem = categories.FirstOrDefault(c => c.Value == book.CategoryId.ToString());
        if (selectedItem != null)
        {
            selectedItem.Selected = true;
        }

        ViewBag.CategoryId = categories;
        return View(book);
    }

    // POST: BOOKS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin, Employee")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Title,Author,Publisher,YearOfPublication,CategoryId,Stock,ImageUrl,ImageFile")] Book book)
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
                if (book.ImageFile != null)
                {
                    book.ImageUrl = await _imageHelper.UploadImageAsync(book.ImageFile, "books");
                }
                else
                {
                    var existingBook = await _bookRepository.GetByIdAsync(book.Id);
                    if (existingBook != null)
                    {
                        book.ImageUrl = existingBook.ImageUrl;
                    }
                }
                book.User = await _userHelper.GetUserByEmailAsync(this.User.Identity.Name);
                await _bookRepository.UpdateAsync(book);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _bookRepository.ExistAsync(book.Id))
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
        var categories = _categoryRepository.GetComboBoxCategories().ToList();
        var selectedItem = categories.FirstOrDefault(c => c.Value == book.CategoryId.ToString());
        if (selectedItem != null)
        {
            selectedItem.Selected = true;
        }

        ViewBag.CategoryId = categories;
        return View(book);
    }

    [Authorize(Roles = "Admin, Employee")]
    // GET: BOOKS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        var book = await _bookRepository.GetBookWithCategoryAsync(id.Value);
        if (book == null)
        {
            return new NotFoundViewResult("BookNotFound");
        }

        return View(book);
    }

    [Authorize(Roles = "Admin, Employee")]
    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _bookRepository.GetBookWithCategoryAsync(id);
        if (book != null)
        {
            bool hasLoans = await _bookRepository.HasLoansAsync(id);

            if (hasLoans)
            {
                ModelState.AddModelError(string.Empty, "This book cannot be deleted because it has a loan history.");
                return View(book);
            }

            bool hasReservations = await _bookRepository.HasReservationsAsync(id);
            if (hasReservations)
            {
                ModelState.AddModelError(string.Empty, "This book cannot be deleted because it has reservations associated with it.");
                return View(book);
            }
            await _bookRepository.DeleteAsync(book);
        }

        return RedirectToAction(nameof(Index));
    }

    public IActionResult BookNotFound()
    {
        return View();
    }
}
