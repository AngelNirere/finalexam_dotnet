using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    public class Message
    {
        public int Id { get; set; }

        public int RequestId { get; set; }
        public MentorshipRequest? Request { get; set; }

        public int SenderId { get; set; }
        public User? Sender { get; set; }

        [Required(ErrorMessage = "Please type a message.")]
        [StringLength(1000, ErrorMessage = "A message can have at most 1000 characters.")]
        public string Body { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.Now;
    }
}