using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class MentorshipRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Mentee name is required.")]
        [StringLength(100)]
        [Display(Name = "Mentee Name")]
        public string MenteeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mentee email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(120)]
        [Display(Name = "Mentee Email")]
        public string MenteeEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Goal is required.")]
        [StringLength(255)]
        public string Goal { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [Display(Name = "Request Date")]
        public DateTime RequestDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Please select a mentor.")]
        [Display(Name = "Mentor")]
        public int MentorId { get; set; }

        public Mentor? Mentor { get; set; }
    }
}
