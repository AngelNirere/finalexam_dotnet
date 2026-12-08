using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize]
    public class FeedbackController : Controller
    {
        private readonly AppDbContext _context;

        public FeedbackController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentEmail =>
            User.FindFirstValue(ClaimTypes.Email)!;

        private bool IsParticipant(Session s) =>
            (User.IsInRole("Mentee") && s.Request!.MenteeEmail == CurrentEmail) ||
            (User.IsInRole("Mentor") && s.Request!.Mentor!.UserId == CurrentUserId);

        private async Task<Session?> LoadSession(int id)
        {
            return await _context.Sessions
                .Include(s => s.Request).ThenInclude(r => r!.Mentor)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        // READ: feedback from the sessions the user takes part in (Admin sees all)
        public async Task<IActionResult> Index()
        {
            var query = _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Session).ThenInclude(s => s!.Request).ThenInclude(r => r!.Mentor)
                .AsQueryable();

            if (User.IsInRole("Mentee"))
                query = query.Where(f => f.Session!.Request!.MenteeEmail == CurrentEmail);
            else if (User.IsInRole("Mentor"))
                query = query.Where(f => f.Session!.Request!.Mentor!.UserId == CurrentUserId);

            var feedback = await query.OrderByDescending(f => f.CreatedAt).ToListAsync();
            return View(feedback);
        }

        // CREATE: show form
        [Authorize(Roles = "Mentee,Mentor")]
        public async Task<IActionResult> Create(int sessionId)
        {
            var session = await LoadSession(sessionId);
            if (session == null) return NotFound();
            if (!IsParticipant(session)) return Forbid();

            if (session.Status != "Completed")
            {
                TempData["Error"] = "You can give feedback only after a session is completed.";
                return RedirectToAction("Index", "Sessions");
            }

            if (await _context.Feedbacks.AnyAsync(f => f.SessionId == sessionId && f.UserId == CurrentUserId))
            {
                TempData["Error"] = "You have already given feedback for this session.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.SessionInfo = session.SessionDate.ToString("yyyy-MM-dd HH:mm") + " - " + session.Topic +
                " (" + session.Request!.MenteeName + " with " + session.Request.Mentor!.FullName + ")";
            return View(new Feedback { SessionId = sessionId });
        }

        // CREATE: save form
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentee,Mentor")]
        public async Task<IActionResult> Create(
            [Bind("SessionId,Rating,Comment")] Feedback feedback)
        {
            var session = await LoadSession(feedback.SessionId);
            if (session == null) return NotFound();
            if (!IsParticipant(session)) return Forbid();

            if (session.Status != "Completed")
            {
                TempData["Error"] = "You can give feedback only after a session is completed.";
                return RedirectToAction("Index", "Sessions");
            }

            if (await _context.Feedbacks.AnyAsync(f => f.SessionId == feedback.SessionId && f.UserId == CurrentUserId))
            {
                TempData["Error"] = "You have already given feedback for this session.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.SessionInfo = session.SessionDate.ToString("yyyy-MM-dd HH:mm") + " - " + session.Topic +
                    " (" + session.Request!.MenteeName + " with " + session.Request.Mentor!.FullName + ")";
                return View(feedback);
            }

            feedback.UserId = CurrentUserId;
            feedback.CreatedAt = DateTime.Now;
            _context.Feedbacks.Add(feedback);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thank you! Your feedback was saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}