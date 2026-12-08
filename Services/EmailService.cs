using System.Net;
using System.Net.Mail;

namespace SmartMatchMVC.Services
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public EmailService(IConfiguration config, IWebHostEnvironment env)
        {
            _config = config;
            _env = env;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var host = _config["Email:SmtpHost"];

            if (string.IsNullOrWhiteSpace(host))
            {
                // No SMTP configured: save the email as a text file instead
                var folder = Path.Combine(_env.ContentRootPath, "SentEmails");
                Directory.CreateDirectory(folder);
                var fileName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.txt";
                var content = $"To: {to}{Environment.NewLine}Subject: {subject}{Environment.NewLine}{Environment.NewLine}{body}";
                await File.WriteAllTextAsync(Path.Combine(folder, fileName), content);
                return;
            }

            var port = int.TryParse(_config["Email:SmtpPort"], out var p) ? p : 587;
            var user = _config["Email:Username"];
            var password = _config["Email:Password"];
            var from = _config["Email:From"] ?? user ?? "noreply@smartmatch.com";

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(user, password)
            };
            using var message = new MailMessage(from, to, subject, body);
            await client.SendMailAsync(message);
        }
    }
}