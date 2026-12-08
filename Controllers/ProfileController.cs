using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;

        private static readonly string[] Levels = { "Beginner", "Intermediate", "Advanced" };

        public ProfileController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Send each role to its own profile page
        public IActionResult Index()
        {
            if (User.IsInRole("Mentee")) return RedirectToAction(nameof(EditMentee));
            if (User.IsInRole("Mentor")) return RedirectToAction(nameof(EditMentor));
            return RedirectToAction("Index", "Users");
        }

        // ---------- MENTEE PROFILE ----------

        [Authorize(Roles = "Mentee")]
        public async Task<IActionResult> EditMentee()
        {
            var profile = await _context.MenteeProfiles
                .FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
            return View(profile ?? new MenteeProfile());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentee")]
        public async Task<IActionResult> EditMentee(
            [Bind("Skills,Interests,Industry,Goals,ExperienceLevel")] MenteeProfile model)
        {
            if (!Levels.Contains(model.ExperienceLevel))
                ModelState.AddModelError("ExperienceLevel", "Choose Beginner, Intermediate or Advanced.");

            if (!ModelState.IsValid) return View(model);

            var existing = await _context.MenteeProfiles
                .FirstOrDefaultAsync(p => p.UserId == CurrentUserId);

            if (existing == null)
            {
                model.UserId = CurrentUserId;
                _context.MenteeProfiles.Add(model);
            }
            else
            {
                existing.Skills = model.Skills;
                existing.Interests = model.Interests;
                existing.Industry = model.Industry;
                existing.Goals = model.Goals;
                existing.ExperienceLevel = model.ExperienceLevel;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Profile saved successfully.";
            return RedirectToAction(nameof(EditMentee));
        }

        // ---------- MENTOR PROFILE ----------

        [Authorize(Roles = "Mentor")]
        public async Task<IActionResult> EditMentor()
        {
            var mentor = await _context.Mentors
                .FirstOrDefaultAsync(m => m.UserId == CurrentUserId);

            if (mentor == null)
            {
                mentor = new Mentor
                {
                    FullName = User.Identity!.Name!,
                    Email = User.FindFirstValue(ClaimTypes.Email)!
                };
            }
            return View(mentor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Mentor")]
        public async Task<IActionResult> EditMentor(
            [Bind("Skills,Industry,ExperienceYears,MaxMentees,IsAvailable")] Mentor model)
        {
            // Name and email always come from the account, not from the form
            var userName = User.Identity!.Name!;
            var email = User.FindFirstValue(ClaimTypes.Email)!;
            ModelState.Remove("FullName");
            ModelState.Remove("Email");

            if (await _context.Mentors.AnyAsync(m => m.Email == email && m.UserId != CurrentUserId))
                ModelState.AddModelError(string.Empty,
                    "A mentor profile with your email already exists. Contact the administrator.");

            if (!ModelState.IsValid)
            {
                model.FullName = userName;
                model.Email = email;
                return View(model);
            }

            var existing = await _context.Mentors
                .FirstOrDefaultAsync(m => m.UserId == CurrentUserId);

            if (existing == null)
            {
                model.UserId = CurrentUserId;
                model.FullName = userName;
                model.Email = email;
                model.CreatedAt = DateTime.Now;
                _context.Mentors.Add(model);
            }
            else
            {
                existing.Skills = model.Skills;
                existing.Industry = model.Industry;
                existing.ExperienceYears = model.ExperienceYears;
                existing.MaxMentees = model.MaxMentees;
                existing.IsAvailable = model.IsAvailable;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Profile saved successfully.";
            return RedirectToAction(nameof(EditMentor));
        }
    }
}