using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class Mentor
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Industry is required.")]
        [StringLength(80)]
        public string Industry { get; set; } = string.Empty;

        [Required(ErrorMessage = "Skills are required.")]
        [StringLength(255)]
        public string Skills { get; set; } = string.Empty;

        [Range(0, 60, ErrorMessage = "Experience must be between 0 and 60 years.")]
        [Display(Name = "Experience (years)")]
        public int ExperienceYears { get; set; }

        [Range(1, 20, ErrorMessage = "Max mentees must be between 1 and 20.")]
        [Display(Name = "Max Mentees")]
        public int MaxMentees { get; set; } = 3;

        [Display(Name = "Available")]
        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int? UserId { get; set; }
        public User? User { get; set; }

        public List<MentorshipRequest> Requests { get; set; } = new();
    }
}