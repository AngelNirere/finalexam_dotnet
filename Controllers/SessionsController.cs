using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize]
    public class SessionsController : Controller
    {
        private readonly AppDbContext _context;

        public SessionsController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentEmail =>
            User.FindFirstValue(ClaimTypes.Email)!;

        // The mentorships (requests) the current user takes part in
        private IQueryable<MentorshipRequest> MyRequests()
        {
            var query = _context.MentorshipRequests.Include(r => r.Mentor).AsQueryable();

            if (User.IsInRole("Mentee"))
                query = query.Where(r => r.MenteeEmail == CurrentEmail);
            else if (User.IsInRole("Mentor"))
                query = query.Where(r => r.Mentor!.UserId == CurrentUserId);

            return query;
        }

        private bool IsParticipant(Session s) =>
            User.IsInRole("Admin") ||
            (User.IsInRole("Mentee") && s.Request!.MenteeEmail == CurrentEmail) ||
            (User.IsInRole("Mentor") && s.Request!.Mentor!.UserId == CurrentUserId);

        // Notify the other person in the mentorship (the admin action notifies both)
        private async Task NotifyOthers(MentorshipRequest request, int sessionId, string message)
        {
            var recipients = new List<int>();

            bool notifyMentor = User.IsInRole("Mentee") || User.IsInRole("Admin");
            bool notifyMentee = User.IsInRole("Mentor") || User.IsInRole("Admin");

            if (notifyMentor && request.Mentor?.UserId != null)
                recipients.Add(request.Mentor.UserId.Value);

            if (notifyMentee)
            {
                var menteeUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == request.MenteeEmail);
                if (menteeUser != null) recipients.Add(menteeUser.Id);
            }

            foreach (var userId in recipients.Distinct())
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = userId,
                    SessionId = sessionId,
                    Type = "Session",
                    Message = message,
                    CreatedAt = DateTime.Now
                });
            }
        }

        private async Task LoadRequests(int? selectedId = null)
        {
            var accepted = await MyRequests()
                .Where(r => r.Status == "Accepted")
                .OrderBy(r => r.MenteeName)
                .ToListAsync();

            ViewBag.Requests = new SelectList(
                accepted.Select(r => new
                {
                    r.Id,
                    Label = r.MenteeName + " with " + r.Mentor!.FullName + " - " + r.Goal
                }),
                "Id", "Label", selectedId);
        }

        // READ: each role sees only its own sessions (Admin sees all)
        public async Task<IActionResult> Index()
        {
            var query = _context.Sessions
                .Include(s => s.Request).ThenInclude(r => r!.Mentor)
                .AsQueryable();

            if (User.IsInRole("Mentee"))
                query = query.Where(s => s.Request!.MenteeEmail == CurrentEmail);
            else if (User.IsInRole("Mentor"))
                query = query.Where(s => s.Request!.Mentor!.UserId == CurrentUserId);

            var sessions = await query.OrderBy(s => s.SessionDate).ToListAsync();
            return View(sessions);
        }

        // CREATE: show form
        [Authorize(Roles = "Mentee,Mentor")]
        public async Task<IActionResult> Create(int? requestId)
        {
            await LoadRequests(requestId);
            return View(new Session { SessionDate = DateTime.Today.AddDays(1).AddHours(10) });
        }

        // CREATE: save form
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentee,Mentor")]
        public async Task<IActionResult> Create(
            [Bind("RequestId,SessionDate,Topic")] Session session)
        {
            var request = await MyRequests()
                .FirstOrDefaultAsync(r => r.Id == session.RequestId && r.Status == "Accepted");

            if (request == null)
                ModelState.AddModelError("RequestId", "Choose one of your accepted mentorships.");

            if (session.SessionDate <= DateTime.Now)
                ModelState.AddModelError("SessionDate", "The session must be in the future.");

            if (request != null)
            {
                var mentorDates = await _context.Sessions
                    .Where(s => s.Status == "Scheduled" && s.Request!.MentorId == request.MentorId)
                    .Select(s => s.SessionDate)
                    .ToListAsync();

                if (mentorDates.Any(d => Math.Abs((d - session.SessionDate).TotalMinutes) < 60))
                    ModelState.AddModelError("SessionDate",
                        "The mentor already has a session around that time. Choose another time.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRequests(session.RequestId);
                return View(session);
            }

            session.Status = "Scheduled";
            session.CreatedAt = DateTime.Now;
            _context.Sessions.Add(session);
            await _context.SaveChangesAsync();

            // Notify the other person (the session now has an Id)
            await NotifyOthers(request!, session.Id,
                $"New session scheduled: '{session.Topic}' on {session.SessionDate:yyyy-MM-dd HH:mm}.");
            await _context.SaveChangesAsync();

            TempData["Success"] = "Session scheduled successfully.";
            return RedirectToAction(nameof(Index));
        }

        // CANCEL (mentee, mentor or admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var session = await _context.Sessions
                .Include(s => s.Request).ThenInclude(r => r!.Mentor)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (session == null) return NotFound();
            if (!IsParticipant(session)) return Forbid();

            if (session.Status != "Scheduled")
            {
                TempData["Error"] = "Only scheduled sessions can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            session.Status = "Cancelled";

            await NotifyOthers(session.Request!, session.Id,
                $"Session cancelled: '{session.Topic}' on {session.SessionDate:yyyy-MM-dd HH:mm}.");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Session cancelled.";
            return RedirectToAction(nameof(Index));
        }

        // COMPLETE (mentor only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentor")]
        public async Task<IActionResult> Complete(int id)
        {
            var session = await _context.Sessions
                .Include(s => s.Request).ThenInclude(r => r!.Mentor)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (session == null) return NotFound();
            if (!IsParticipant(session)) return Forbid();

            if (session.Status != "Scheduled")
            {
                TempData["Error"] = "Only scheduled sessions can be completed.";
                return RedirectToAction(nameof(Index));
            }

            session.Status = "Completed";
            await _context.SaveChangesAsync();
            TempData["Success"] = "Session marked as completed.";
            return RedirectToAction(nameof(Index));
        }
    }
}