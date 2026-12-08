using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    // What the mentee types in the search form
    public class MatchSearch
    {
        [Required(ErrorMessage = "Enter at least one skill or interest.")]
        [StringLength(255)]
        [Display(Name = "Your skills / interests (separate with commas)")]
        public string Skills { get; set; } = string.Empty;

        [Required(ErrorMessage = "Industry is required.")]
        [StringLength(80)]
        public string Industry { get; set; } = string.Empty;
    }

    // One ranked mentor in the results
    public class MatchResult
    {
        public Mentor Mentor { get; set; } = null!;
        public double Score { get; set; }
        public List<string> CommonTerms { get; set; } = new();
    }
}