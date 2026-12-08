using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class Session
    {
        public int Id { get; set; }

        public int RequestId { get; set; }
        public MentorshipRequest? Request { get; set; }

        [Required(ErrorMessage = "Please choose a date and time.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Date and Time")]
        public DateTime SessionDate { get; set; }

        [Required(ErrorMessage = "Topic is required.")]
        [StringLength(150)]
        public string Topic { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}