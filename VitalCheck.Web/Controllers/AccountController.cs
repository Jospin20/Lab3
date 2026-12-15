using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;
using VitalCheck.Web.ViewModels;

namespace VitalCheck.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly VitalCheckDbContext _db;

        public AccountController(VitalCheckDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLowerInvariant();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null || !PasswordHasher.VerifyPassword(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password. Please verify your credentials.");
                return View(model);
            }

            await SignInUserAsync(user, model.RememberMe);
            TempData["SuccessMessage"] = $"Welcome back, {user.FullName}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (model.UserRole != "Individual" && model.UserRole != "Instructor")
            {
                ModelState.AddModelError(nameof(model.UserRole), "Role must be either Individual or Instructor.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLowerInvariant();

            // Duplicate email check (prevents unique key violation and shows friendly validation message)
            bool emailExists = await _db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email address already exists. Please sign in or use a different email.");
                return View(model);
            }

            try
            {
                var newUser = new User
                {
                    FullName = model.FullName.Trim(),
                    Email = normalizedEmail,
                    PasswordHash = PasswordHasher.HashPassword(model.Password),
                    UserRole = model.UserRole,
                    DateRegistered = DateTime.Now
                };

                _db.Users.Add(newUser);
                await _db.SaveChangesAsync();

                // Automatically create a linked ClientProfile for Individual accounts
                if (newUser.IsIndividual)
                {
                    var profile = new ClientProfile
                    {
                        UserID = newUser.UserID,
                        InstructorID = null,
                        FullName = newUser.FullName,
                        Age = 25,
                        Sex = "Male",
                        Height = 170.00m,
                        Weight = 70.00m,
                        DateCreated = DateTime.Now
                    };
                    _db.ClientProfiles.Add(profile);
                    await _db.SaveChangesAsync();
                }

                await SignInUserAsync(newUser, isPersistent: false);
                TempData["SuccessMessage"] = newUser.IsIndividual
                    ? $"Account created! Welcome, {newUser.FullName}. Update your profile details or run your first health assessment."
                    : $"Instructor account created! Welcome, {newUser.FullName}. Register your first client to get started.";

                return RedirectToAction("Index", "Home");
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to complete registration. The email address may already be in use.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "You have been signed out safely.";
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInUserAsync(User user, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.UserRole)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = isPersistent });
        }
    }
}
