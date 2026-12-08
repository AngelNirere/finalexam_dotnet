using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MentorsController : Controller
    {
        private readonly AppDbContext _context;

        public MentorsController(AppDbContext context)
        {
            _context = context;
        }

        // READ: list all mentors
        public async Task<IActionResult> Index()
        {
            var mentors = await _context.Mentors.OrderBy(m => m.FullName).ToListAsync();
            return View(mentors);
        }

        // READ: one mentor with their requests
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var mentor = await _context.Mentors
                .Include(m => m.Requests)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (mentor == null) return NotFound();
            return View(mentor);
        }

        // CREATE: show form
        public IActionResult Create()
        {
            return View();
        }

        // CREATE: save form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FullName,Email,Industry,Skills,ExperienceYears,MaxMentees,IsAvailable")] Mentor mentor)
        {
            if (await _context.Mentors.AnyAsync(m => m.Email == mentor.Email))
                ModelState.AddModelError("Email", "A mentor with this email already exists.");

            if (!ModelState.IsValid) return View(mentor);

            mentor.CreatedAt = DateTime.Now;
            _context.Add(mentor);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Mentor added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE: show form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var mentor = await _context.Mentors.FindAsync(id);
            if (mentor == null) return NotFound();
            return View(mentor);
        }

        // UPDATE: save changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,FullName,Email,Industry,Skills,ExperienceYears,MaxMentees,IsAvailable")] Mentor mentor)
        {
            if (id != mentor.Id) return NotFound();

            if (await _context.Mentors.AnyAsync(m => m.Email == mentor.Email && m.Id != mentor.Id))
                ModelState.AddModelError("Email", "Another mentor already uses this email.");

            if (!ModelState.IsValid) return View(mentor);

            var existing = await _context.Mentors.FindAsync(id);
            if (existing == null) return NotFound();

            existing.FullName = mentor.FullName;
            existing.Email = mentor.Email;
            existing.Industry = mentor.Industry;
            existing.Skills = mentor.Skills;
            existing.ExperienceYears = mentor.ExperienceYears;
            existing.MaxMentees = mentor.MaxMentees;
            existing.IsAvailable = mentor.IsAvailable;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Mentor updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: confirmation page
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var mentor = await _context.Mentors.FirstOrDefaultAsync(m => m.Id == id);
            if (mentor == null) return NotFound();
            return View(mentor);
        }

        // DELETE: confirmed
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var mentor = await _context.Mentors.FindAsync(id);
            if (mentor != null)
            {
                _context.Mentors.Remove(mentor);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Mentor deleted successfully.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}