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
    public class RequestsController : Controller
    {
        private readonly AppDbContext _context;

        private static readonly string[] AllowedStatuses = { "Pending", "Accepted", "Rejected" };

        public RequestsController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentEmail =>
            User.FindFirstValue(ClaimTypes.Email)!;

        private async Task LoadDropdowns(int? selectedMentorId = null, string? selectedStatus = null, bool availableOnly = false)
        {
            var query = _context.Mentors.AsQueryable();
            if (availableOnly) query = query.Where(m => m.IsAvailable);
            var mentors = await query.OrderBy(m => m.FullName).ToListAsync();

            ViewBag.Mentors = new SelectList(mentors, "Id", "FullName", selectedMentorId);
            ViewBag.Statuses = new SelectList(AllowedStatuses, selectedStatus);
        }

        private async Task<bool> IsMentorFull(Mentor mentor)
        {
            var accepted = await _context.MentorshipRequests
                .CountAsync(r => r.MentorId == mentor.Id && r.Status == "Accepted");
            return accepted >= mentor.MaxMentees;
        }

        private bool CanDelete(MentorshipRequest r) =>
            User.IsInRole("Admin") ||
            (User.IsInRole("Mentee") && r.MenteeEmail == CurrentEmail && r.Status == "Pending");

        // READ: each role sees only its own requests (Admin sees all)
        public async Task<IActionResult> Index()
        {
            var query = _context.MentorshipRequests.Include(r => r.Mentor).AsQueryable();

            if (User.IsInRole("Mentee"))
                query = query.Where(r => r.MenteeEmail == CurrentEmail);
            else if (User.IsInRole("Mentor"))
                query = query.Where(r => r.Mentor!.UserId == CurrentUserId);

            var requests = await query.OrderByDescending(r => r.RequestDate).ToListAsync();
            return View(requests);
        }

        // CREATE (Mentee): show form
        [Authorize(Roles = "Mentee")]
        public async Task<IActionResult> Create(int? mentorId)
        {
            await LoadDropdowns(mentorId, null, true);
            return View(new MentorshipRequest());
        }

        // CREATE (Mentee): save form
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentee")]
        public async Task<IActionResult> Create(
            [Bind("Goal,MentorId")] MentorshipRequest request)
        {
            // Name and email always come from the logged-in account
            ModelState.Remove("MenteeName");
            ModelState.Remove("MenteeEmail");
            request.MenteeName = User.Identity!.Name!;
            request.MenteeEmail = CurrentEmail;

            var mentor = await _context.Mentors.FindAsync(request.MentorId);
            if (mentor == null)
                ModelState.AddModelError("MentorId", "Please select a valid mentor.");
            else if (!mentor.IsAvailable)
                ModelState.AddModelError("MentorId", "This mentor is not available right now.");
            else if (await IsMentorFull(mentor))
                ModelState.AddModelError("MentorId", "This mentor has reached the maximum number of mentees.");

            if (await _context.MentorshipRequests.AnyAsync(r =>
                    r.MentorId == request.MentorId &&
                    r.MenteeEmail == request.MenteeEmail &&
                    r.Status == "Pending"))
                ModelState.AddModelError("MentorId", "You already have a pending request to this mentor.");

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(request.MentorId, null, true);
                return View(request);
            }

            request.Status = "Pending";
            request.RequestDate = DateTime.Now;
            _context.Add(request);

            // Notify the mentor (if the mentor has a login account)
            if (mentor!.UserId != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = mentor.UserId.Value,
                    Type = "Request",
                    Message = $"New mentorship request from {request.MenteeName}: {request.Goal}",
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Request sent successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ACCEPT or REJECT (Mentor): only for requests sent to this mentor
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentor")]
        public async Task<IActionResult> Decide(int id, string decision)
        {
            var request = await _context.MentorshipRequests
                .Include(r => r.Mentor)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return NotFound();

            if (request.Mentor == null || request.Mentor.UserId != CurrentUserId)
                return Forbid();

            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request has already been answered.";
                return RedirectToAction(nameof(Index));
            }

            if (decision == "Accept")
            {
                if (await IsMentorFull(request.Mentor))
                {
                    TempData["Error"] = "You have reached your maximum number of mentees.";
                    return RedirectToAction(nameof(Index));
                }
                request.Status = "Accepted";
            }
            else if (decision == "Reject")
            {
                request.Status = "Rejected";
            }
            else
            {
                return BadRequest();
            }

            // Notify the mentee about the decision
            var menteeUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.MenteeEmail);
            if (menteeUser != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = menteeUser.Id,
                    Type = "Decision",
                    Message = $"{request.Mentor.FullName} {request.Status.ToLower()} your request: {request.Goal}",
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Request " + request.Status.ToLower() + ".";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE (Admin override): show form
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var request = await _context.MentorshipRequests.FindAsync(id);
            if (request == null) return NotFound();
            await LoadDropdowns(request.MentorId, request.Status);
            return View(request);
        }

        // UPDATE (Admin override): save changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,MenteeName,MenteeEmail,Goal,Status,MentorId")] MentorshipRequest request)
        {
            if (id != request.Id) return NotFound();

            if (!AllowedStatuses.Contains(request.Status))
                ModelState.AddModelError("Status", "Choose Pending, Accepted or Rejected.");

            if (!await _context.Mentors.AnyAsync(m => m.Id == request.MentorId))
                ModelState.AddModelError("MentorId", "Please select a valid mentor.");

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(request.MentorId, request.Status);
                return View(request);
            }

            var existing = await _context.MentorshipRequests.FindAsync(id);
            if (existing == null) return NotFound();

            existing.MenteeName = request.MenteeName;
            existing.MenteeEmail = request.MenteeEmail;
            existing.Goal = request.Goal;
            existing.Status = request.Status;
            existing.MentorId = request.MentorId;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Request updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: confirmation page (Admin, or the Mentee who owns a pending request)
        [Authorize(Roles = "Mentee,Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var request = await _context.MentorshipRequests
                .Include(r => r.Mentor)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return NotFound();
            if (!CanDelete(request)) return Forbid();
            return View(request);
        }

        // DELETE: confirmed
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentee,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var request = await _context.MentorshipRequests.FindAsync(id);
            if (request == null) return RedirectToAction(nameof(Index));
            if (!CanDelete(request)) return Forbid();

            _context.MentorshipRequests.Remove(request);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Request deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}