using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly AppDbContext _context;

        public NotificationsController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentEmail =>
            User.FindFirstValue(ClaimTypes.Email)!;

        // Create a reminder for each scheduled session in the next 24 hours (once per session)
        private async Task CreateReminders()
        {
            var now = DateTime.Now;
            var limit = now.AddHours(24);

            var query = _context.Sessions
                .Include(s => s.Request).ThenInclude(r => r!.Mentor)
                .Where(s => s.Status == "Scheduled" && s.SessionDate > now && s.SessionDate <= limit);

            if (User.IsInRole("Mentee"))
                query = query.Where(s => s.Request!.MenteeEmail == CurrentEmail);
            else if (User.IsInRole("Mentor"))
                query = query.Where(s => s.Request!.Mentor!.UserId == CurrentUserId);
            else
                return;

            var sessions = await query.ToListAsync();

            foreach (var s in sessions)
            {
                bool exists = await _context.Notifications.AnyAsync(n =>
                    n.UserId == CurrentUserId && n.SessionId == s.Id && n.Type == "Reminder");
                if (exists) continue;

                string other = User.IsInRole("Mentee") ? s.Request!.Mentor!.FullName : s.Request!.MenteeName;

                _context.Notifications.Add(new Notification
                {
                    UserId = CurrentUserId,
                    SessionId = s.Id,
                    Type = "Reminder",
                    Message = $"Reminder: session '{s.Topic}' with {other} on {s.SessionDate:yyyy-MM-dd HH:mm}.",
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }

        // READ: the current user's own notifications
        public async Task<IActionResult> Index()
        {
            await CreateReminders();

            var notifications = await _context.Notifications
                .Where(n => n.UserId == CurrentUserId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notifications);
        }

        // MARK ONE as read
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var n = await _context.Notifications
                .FirstOrDefaultAsync(x => x.Id == id && x.UserId == CurrentUserId);
            if (n == null) return NotFound();

            n.IsRead = true;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // MARK ALL as read
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var unread = await _context.Notifications
                .Where(n => n.UserId == CurrentUserId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread) n.IsRead = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "All notifications marked as read.";
            return RedirectToAction(nameof(Index));
        }
    }
}