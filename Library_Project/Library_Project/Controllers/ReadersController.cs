
using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin,Employee")]
public class ReadersController : Controller
{
    private readonly IReaderRepository _readerRepository;
    private readonly DataContext _context;
    private readonly IUserHelper _userHelper;
    private readonly IMailHelper _mailHelper;

    public ReadersController(IReaderRepository readerRepository, DataContext context, IUserHelper userHelper,
        IMailHelper mailHelper)
    {
        _readerRepository = readerRepository;
        _context = context;
        _userHelper = userHelper;
        _mailHelper = mailHelper;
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

        if (string.IsNullOrWhiteSpace(reader.ReaderCode))
        {
            reader.ReaderCode = $"RDR-{reader.Id:D4}";
        }

        reader.Status = ReaderStatus.Approved;
        await _readerRepository.UpdateAsync(reader);
        await _readerRepository.SaveAllAsync();

        var user = !string.IsNullOrWhiteSpace(reader.UserId)
            ? await _userHelper.GetUserByIdAsync(reader.UserId)
            : await _userHelper.GetUserByEmailAsync(reader.EmailAddress);

        if (user != null && !string.IsNullOrWhiteSpace(user.Email))
        {
            string myToken = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
            string tokenLink = Url.Action("ConfirmEmail", "Account", new
            {
                userid = user.Id,
                token = myToken
            }, protocol: HttpContext.Request.Scheme);

            string body = $@"
                    <h1>Registration Approved</h1>
                    <p>Hello <strong>{reader.Name}</strong>,</p>
                    <p>Your reader registration has been approved by the administrator.</p>
                    <p><strong>Your Reader Code:</strong> <code>{reader.ReaderCode}</code></p>
                    <p>To confirm your email address and activate your account, please click the link below:</p>
                    <p><a href=""{tokenLink}"">Confirm Email</a></p>";

            Response mailResponse = _mailHelper.SendMail(user.Email, "Reader Approval & Email Confirmation", body);

            if (!mailResponse.IsSuccess)
            {
                TempData["Error"] = $"Reader {reader.Name} ({reader.ReaderCode}) was approved, but the email could not be sent: {mailResponse.Message}";
                return RedirectToAction(nameof(PendingApproval));

            }
        }
        TempData["Success"] = $"Reader {reader.Name} approved with code {reader.ReaderCode} and confirmation email sent!";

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
            var existingUser = await _userHelper.GetUserByEmailAsync(reader.EmailAddress);
            if(existingUser != null)
            {
                ModelState.AddModelError(string.Empty, "A user with this email already exists.");
                PopulateTypeReaderViewBag();
                return View(reader);
            }

            var nameParts = (reader.Name ?? string.Empty).Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var firstName = nameParts.Length > 0 ? nameParts[0] : reader.Name;
            var lastName = nameParts.Length > 1 ? nameParts[1] : string.Empty;

            var user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                Email = reader.EmailAddress,
                UserName = reader.EmailAddress
            };


            string tempPassword = $"Temp#{Guid.NewGuid():N}1aA!";
            var createUserResult = await _userHelper.AddUserAsync(user, tempPassword);
            if (createUserResult != IdentityResult.Success)
            {
                foreach (var error in createUserResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                PopulateTypeReaderViewBag();
                return View(reader);
            }

            await _userHelper.CheckRoleAsync("Reader");
            await _userHelper.AddUserToRoleAsync(user, "Reader");


            var confirmToken = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
            await _userHelper.ConfirmEmailAsync(user, confirmToken);

            reader.UserId = user.Id;
            reader.Status = ReaderStatus.Approved;

            await _readerRepository.CreateAsync(reader);
            await _readerRepository.SaveAllAsync();

            if (string.IsNullOrWhiteSpace(reader.ReaderCode))
            {
                reader.ReaderCode = $"RDR-{reader.Id:D4}";
                await _readerRepository.UpdateAsync(reader);
                await _readerRepository.SaveAllAsync();
            }

            string resetToken = await _userHelper.GeneratePasswordResetTokenAsync(user);
            string resetLink = Url.Action("ResetPassword", "Account", new
            {
                token = resetToken,
                userName = user.Email
            }, protocol: HttpContext.Request.Scheme);

            string body = $@"
            <h1>Reader Account Created</h1>
            <p>Hello <strong>{reader.Name}</strong>,</p>
            <p>Your reader account has been created and approved by the administrator.</p>
            <p><strong>Your Reader Code:</strong> <code>{reader.ReaderCode}</code></p>
            <p>To set your password and start using your account, please click the link below:</p>
            <p><a href=""{resetLink}"">Set Password</a></p>";

            Response mailResponse = _mailHelper.SendMail(user.Email, "Reader Account Created - Set Your Password", body);

            if (!mailResponse.IsSuccess)
            {
                TempData["Error"] = $"Reader {reader.Name} ({reader.ReaderCode}) was created, but the email could not be sent: {mailResponse.Message}";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Reader {reader.Name} created and approved with code {reader.ReaderCode}. Password setup email sent!";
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
