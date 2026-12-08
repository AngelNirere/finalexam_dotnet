using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;
using SmartMatchMVC.Services;

namespace SmartMatchMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _email;

        public AccountController(AppDbContext context, IEmailService email)
        {
            _context = context;
            _email = email;
        }

        // Only a hash of the reset token is stored in the database
        private static string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        // REGISTER: show form
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        // REGISTER: save new user
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Only Mentee or Mentor can be chosen; nobody can register as Admin
            if (model.Role != "Mentee" && model.Role != "Mentor")
                ModelState.AddModelError("Role", "Choose Mentee or Mentor.");

            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                ModelState.AddModelError("Email", "An account with this email already exists.");

            if (!ModelState.IsValid) return View(model);

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Role = model.Role,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Account created. You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // LOGIN: show form
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        // LOGIN: check password and sign in
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            if (user.IsSuspended)
            {
                ModelState.AddModelError(string.Empty, "This account has been suspended. Contact the administrator.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return RedirectToAction("Index", "Home");
        }

        // LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // FORGOT PASSWORD: show form
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        // FORGOT PASSWORD: create a token and send the email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user != null)
            {
                var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                user.ResetTokenHash = HashToken(token);
                user.ResetTokenExpiry = DateTime.Now.AddHours(1);
                await _context.SaveChangesAsync();

                var link = Url.Action("ResetPassword", "Account",
                    new { email = user.Email, token }, Request.Scheme)!;

                await _email.SendAsync(user.Email, "Smart Match - reset your password",
                    $"Hello {user.FullName},{Environment.NewLine}{Environment.NewLine}" +
                    $"Use this link to choose a new password. It works once and expires in 1 hour:{Environment.NewLine}" +
                    $"{link}{Environment.NewLine}{Environment.NewLine}" +
                    "If you did not ask for this, you can ignore this email.");
            }

            // Same message whether or not the email exists
            TempData["Success"] = "If an account with that email exists, a reset link has been sent.";
            return RedirectToAction(nameof(Login));
        }

        // RESET PASSWORD: show form (opened from the email link)
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
                return NotFound();

            return View(new ResetPasswordViewModel { Email = email, Token = token });
        }

        // RESET PASSWORD: check the token and save the new password
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            bool valid = user != null &&
                user.ResetTokenHash != null &&
                user.ResetTokenExpiry != null &&
                user.ResetTokenExpiry > DateTime.Now &&
                CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(user.ResetTokenHash),
                    Encoding.UTF8.GetBytes(HashToken(model.Token)));

            if (!valid)
            {
                ModelState.AddModelError(string.Empty,
                    "This reset link is invalid or has expired. Please request a new one.");
                return View(model);
            }

            user!.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
            user.ResetTokenHash = null;
            user.ResetTokenExpiry = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your password was changed. You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // Shown when a logged-in user opens a page their role cannot use
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}