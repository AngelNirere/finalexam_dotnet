using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        public int SessionId { get; set; }
        public Session? Session { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Please write a short comment.")]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}