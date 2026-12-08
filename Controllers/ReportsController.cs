using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var report = new ReportViewModel
            {
                // Users
                TotalUsers = await _context.Users.CountAsync(),
                TotalMentees = await _context.Users.CountAsync(u => u.Role == "Mentee"),
                TotalMentors = await _context.Users.CountAsync(u => u.Role == "Mentor"),
                SuspendedUsers = await _context.Users.CountAsync(u => u.IsSuspended),

                // Requests
                TotalRequests = await _context.MentorshipRequests.CountAsync(),
                PendingRequests = await _context.MentorshipRequests.CountAsync(r => r.Status == "Pending"),
                AcceptedRequests = await _context.MentorshipRequests.CountAsync(r => r.Status == "Accepted"),
                RejectedRequests = await _context.MentorshipRequests.CountAsync(r => r.Status == "Rejected"),

                // Sessions
                ScheduledSessions = await _context.Sessions.CountAsync(s => s.Status == "Scheduled"),
                CompletedSessions = await _context.Sessions.CountAsync(s => s.Status == "Completed"),
                CancelledSessions = await _context.Sessions.CountAsync(s => s.Status == "Cancelled"),

                // Feedback
                TotalFeedback = await _context.Feedbacks.CountAsync()
            };

            // A match is an accepted request
            report.TotalMatches = report.AcceptedRequests;

            // An active mentorship is an accepted request with at least one scheduled or completed session
            report.ActiveMentorships = await _context.MentorshipRequests
                .CountAsync(r => r.Status == "Accepted" &&
                    _context.Sessions.Any(s => s.RequestId == r.Id &&
                        (s.Status == "Scheduled" || s.Status == "Completed")));

            // Average rating of feedback given by mentees (about the mentor)
            var menteeRatings = _context.Feedbacks.Where(f => f.User!.Role == "Mentee");

            if (await menteeRatings.AnyAsync())
                report.OverallAverageRating = Math.Round(await menteeRatings.AverageAsync(f => f.Rating), 2);

            // Average rating per mentor
            report.MentorRatings = await menteeRatings
                .GroupBy(f => f.Session!.Request!.Mentor!.FullName)
                .Select(g => new MentorRating
                {
                    MentorName = g.Key,
                    AverageRating = Math.Round(g.Average(f => f.Rating), 2),
                    FeedbackCount = g.Count()
                })
                .OrderByDescending(m => m.AverageRating)
                .ToListAsync();

            return View(report);
        }
    }
}