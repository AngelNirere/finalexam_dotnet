using System.ComponentModel.DataAnnotations;

namespace SmartMatchMVC.Models
{
    // One place for the price and the split
    public static class PaymentSettings
    {
        public const decimal SessionPrice = 20000m;   // RWF per session
        public const decimal PlatformRate = 0.10m;    // 10% for the app, 90% for the mentor
        public const string Currency = "RWF";

        public static decimal PlatformShare => Math.Round(SessionPrice * PlatformRate, 2);
        public static decimal MentorShare => SessionPrice - PlatformShare;
    }

    public class Payment
    {
        public int Id { get; set; }

        public int SessionId { get; set; }
        public Session? Session { get; set; }

        public decimal Amount { get; set; }
        public decimal MentorShare { get; set; }
        public decimal PlatformShare { get; set; }

        // Pending, Paid, Cancelled, Refunded
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        // MTN MoMo, Airtel Money or Card
        [StringLength(20)]
        public string? Method { get; set; }

        [StringLength(40)]
        public string? Reference { get; set; }

        // Masked phone number or last 4 card digits only (never the full number)
        [StringLength(40)]
        public string? PayerInfo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }
    }

    // What the mentee types at checkout. This is never saved to the database.
    public class PayViewModel
    {
        public int SessionId { get; set; }

        [Required(ErrorMessage = "Choose a payment method.")]
        public string Method { get; set; } = "MTN MoMo";

        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Card number")]
        public string? CardNumber { get; set; }

        [Display(Name = "Expiry (MM/YY)")]
        public string? Expiry { get; set; }

        [Display(Name = "CVV")]
        public string? Cvv { get; set; }
    }
}