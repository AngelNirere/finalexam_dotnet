using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;

namespace SmartMatchMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // READ: list all users
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();
            return View(users);
        }

        // SUSPEND or REACTIVATE an account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSuspend(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.Role == "Admin" || user.Id == CurrentUserId)
            {
                TempData["Error"] = "You cannot suspend an administrator account.";
                return RedirectToAction(nameof(Index));
            }

            user.IsSuspended = !user.IsSuspended;
            await _context.SaveChangesAsync();

            TempData["Success"] = user.IsSuspended
                ? "Account suspended."
                : "Account reactivated.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: confirmation page
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            if (user.Role == "Admin" || user.Id == CurrentUserId)
            {
                TempData["Error"] = "You cannot delete an administrator account.";
                return RedirectToAction(nameof(Index));
            }

            return View(user);
        }

        // DELETE: confirmed
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                if (user.Role == "Admin" || user.Id == CurrentUserId)
                {
                    TempData["Error"] = "You cannot delete an administrator account.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Account deleted.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}