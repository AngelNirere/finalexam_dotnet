using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Data;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Controllers
{
    [Authorize]
    public class MatchController : Controller
    {
        private readonly AppDbContext _context;

        public MatchController(AppDbContext context)
        {
            _context = context;
        }

        // Show the search form (filled from the mentee's profile if they have one)
        public async Task<IActionResult> Index()
        {
            var search = new MatchSearch();

            if (User.IsInRole("Mentee"))
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var profile = await _context.MenteeProfiles
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (profile != null)
                {
                    search.Skills = profile.Skills + ", " + profile.Interests;
                    search.Industry = profile.Industry;
                }
            }

            return View(search);
        }

        // Calculate the ranked list of mentors
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(MatchSearch search)
        {
            if (!ModelState.IsValid) return View(search);

            // 1. Turn the mentee profile into a vector
            var menteeVector = BuildVector(search.Skills + " " + search.Industry);

            // 2. Only available mentors
            var mentors = await _context.Mentors.Where(m => m.IsAvailable).ToListAsync();

            // 3. How many accepted mentees each mentor already has
            var acceptedCounts = await _context.MentorshipRequests
                .Where(r => r.Status == "Accepted")
                .GroupBy(r => r.MentorId)
                .Select(g => new { MentorId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.MentorId, x => x.Count);

            var results = new List<MatchResult>();

            foreach (var mentor in mentors)
            {
                acceptedCounts.TryGetValue(mentor.Id, out var current);
                if (current >= mentor.MaxMentees) continue; // mentor is full

                // 4. Mentor vector and cosine similarity
                var mentorVector = BuildVector(mentor.Skills + " " + mentor.Industry);
                var score = CosineSimilarity(menteeVector, mentorVector);
                if (score <= 0) continue; // nothing in common

                results.Add(new MatchResult
                {
                    Mentor = mentor,
                    Score = Math.Round(score * 100, 1),
                    CommonTerms = menteeVector.Keys.Intersect(mentorVector.Keys).ToList()
                });
            }

            // 5. Best matches first
            ViewBag.Results = results.OrderByDescending(r => r.Score).ToList();
            ViewBag.Searched = true;
            return View(search);
        }

        // Split text into lowercase words and count each one
        private static Dictionary<string, int> BuildVector(string text)
        {
            var vector = new Dictionary<string, int>();
            var words = text.ToLower().Split(new[] { ',', ' ', ';', '/' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words)
            {
                vector[word] = vector.TryGetValue(word, out var count) ? count + 1 : 1;
            }
            return vector;
        }

        // cosine = (A . B) / (|A| x |B|)
        private static double CosineSimilarity(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            double dot = 0;
            foreach (var kv in a)
            {
                if (b.TryGetValue(kv.Key, out var other)) dot += kv.Value * other;
            }

            double normA = Math.Sqrt(a.Values.Sum(v => (double)v * v));
            double normB = Math.Sqrt(b.Values.Sum(v => (double)v * v));

            if (normA == 0 || normB == 0) return 0;
            return dot / (normA * normB);
        }
    }
}