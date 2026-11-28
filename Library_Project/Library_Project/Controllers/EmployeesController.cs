using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Helpers;
using Library_Project.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;


namespace Library_Project.Controllers
{
    [Authorize (Roles = "Admin")]
    public class EmployeesController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly DataContext _context;
        private readonly IUserHelper _userHelper;
        private readonly IMailHelper _mailHelper;

        public EmployeesController(UserManager<User> userManager, DataContext context, IUserHelper userHelper,
            IMailHelper mailHelper)
        {
            _userManager = userManager;
            _context = context;
            _userHelper = userHelper;
            _mailHelper = mailHelper;
        }
        public async Task<IActionResult> Index()
        {
            var employees = await _userManager.GetUsersInRoleAsync("Employee");
            return View(employees);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult CreateEmployee()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateEmployee(RegisterNewUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userHelper.GetUserByEmailAsync(model.Username);
                if (user == null)
                {
                    user = new User
                    {
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        Email = model.Username,
                        UserName = model.Username,
                        MustChangePassword = true,
                        EmailConfirmed = true
                    };

                    var result = await _userHelper.AddUserAsync(user, model.Password);
                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                        return View(model);
                    }

                    await _userHelper.AddUserToRoleAsync(user, "Employee");
                    var loginUrl = Url.Action(
                        "Login",
                        "Account",
                        null,
                        protocol: HttpContext.Request.Scheme);

                    string emailBody = $@"
                        <h2>Welcome to the Library team</h2>
                        <p>Hello <strong>{user.FirstName} {user.LastName}</strong>,</p>
                        <p>Your employee account was created by the administrator.</p>
                        <p>
                            <strong>Access email:</strong> {user.Email}<br/>
                            <strong>Current password:</strong> {model.Password}
                        </p>
                        <p>For security reasons, you will be required to change this password the first time you log in to the system.</p>
                        <strong><p><a href=""{loginUrl}"">Click here to access the system</a></p></strong>";

                    Response mailResponse = _mailHelper.SendMail(
                        user.Email,
                        "Library Access - Temporary Credentials",
                        emailBody);

                    if (mailResponse.IsSuccess)
                    {
                        TempData["SuccessMessage"] = "Employee successfully created and email sent!";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = "Employee created, but failed to send email: {mailResponse.Message}";
                    }

                    return RedirectToAction(nameof(Index));

                }

                ModelState.AddModelError(string.Empty, "This email is already registered.");
            }
            return View(model);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Users.FindAsync(id);
            if (employee == null)
            {
                return NotFound();
            }
            return View(employee);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if(id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.FindAsync(id);
            if(user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, User model)
        {
            if (string.IsNullOrEmpty(id) || id != model.Id)
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.Email = model.Email;
                user.UserName = model.Email;

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Employee updated successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(user);
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
