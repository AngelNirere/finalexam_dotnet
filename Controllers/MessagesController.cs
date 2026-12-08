using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize(Roles = "Mentee,Mentor")]
    public class MessagesController : Controller
    {
        private readonly AppDbContext _context;

        public MessagesController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentEmail =>
            User.FindFirstValue(ClaimTypes.Email)!;

        // Accepted mentorships the current user takes part in
        private IQueryable<MentorshipRequest> MyAccepted()
        {
            var query = _context.MentorshipRequests
                .Include(r => r.Mentor)
                .Where(r => r.Status == "Accepted");

            if (User.IsInRole("Mentee"))
                query = query.Where(r => r.MenteeEmail == CurrentEmail);
            else
                query = query.Where(r => r.Mentor!.UserId == CurrentUserId);

            return query;
        }

        private async Task LoadChat(MentorshipRequest request)
        {
            ViewBag.Request = request;
            ViewBag.Messages = await _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.RequestId == request.Id)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        // READ: list of my conversations
        public async Task<IActionResult> Index()
        {
            var requests = await MyAccepted().OrderBy(r => r.MenteeName).ToListAsync();
            return View(requests);
        }

        // READ: one conversation
        public async Task<IActionResult> Chat(int requestId)
        {
            var request = await MyAccepted().FirstOrDefaultAsync(r => r.Id == requestId);
            if (request == null) return NotFound();

            await LoadChat(request);
            return View(new Message { RequestId = requestId });
        }

        // CREATE: send a message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send([Bind("RequestId,Body")] Message message)
        {
            var request = await MyAccepted().FirstOrDefaultAsync(r => r.Id == message.RequestId);
            if (request == null) return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadChat(request);
                return View("Chat", message);
            }

            message.SenderId = CurrentUserId;
            message.SentAt = DateTime.Now;
            _context.Messages.Add(message);

            // Notify the other person in the mentorship
            int? recipientId = null;
            if (User.IsInRole("Mentee"))
            {
                recipientId = request.Mentor?.UserId;
            }
            else
            {
                var menteeUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == request.MenteeEmail);
                recipientId = menteeUser?.Id;
            }

            if (recipientId != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = recipientId.Value,
                    Type = "Message",
                    Message = $"New message from {User.Identity!.Name}.",
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Chat), new { requestId = message.RequestId });
        }
    }
}