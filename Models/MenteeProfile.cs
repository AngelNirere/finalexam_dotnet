using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class MenteeProfile
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        [Required(ErrorMessage = "Skills are required.")]
        [StringLength(255)]
        public string Skills { get; set; } = string.Empty;

        [Required(ErrorMessage = "Interests are required.")]
        [StringLength(255)]
        public string Interests { get; set; } = string.Empty;

        [Required(ErrorMessage = "Industry is required.")]
        [StringLength(80)]
        public string Industry { get; set; } = string.Empty;

        [Required(ErrorMessage = "Goals are required.")]
        [StringLength(255)]
        public string Goals { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose your experience level.")]
        [StringLength(20)]
        [Display(Name = "Experience Level")]
        public string ExperienceLevel { get; set; } = "Beginner";
    }
}