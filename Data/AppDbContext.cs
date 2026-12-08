using Microsoft.EntityFrameworkCore;
using SmartMatchMVC.Models;

namespace SmartMatchMVC.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Mentor> Mentors { get; set; }
        public DbSet<MentorshipRequest> MentorshipRequests { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<MenteeProfile> MenteeProfiles { get; set; }
        public DbSet<Session> Sessions { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Payment> Payments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Mentor>()
                .HasIndex(m => m.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Mentor>()
                .HasMany(m => m.Requests)
                .WithOne(r => r.Mentor)
                .HasForeignKey(r => r.MentorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Mentor>()
                .HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Mentor>()
                .HasIndex(m => m.UserId)
                .IsUnique();

            modelBuilder.Entity<MenteeProfile>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MenteeProfile>()
                .HasIndex(p => p.UserId)
                .IsUnique();

            modelBuilder.Entity<Session>()
                .HasOne(s => s.Request)
                .WithMany()
                .HasForeignKey(s => s.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.Session)
                .WithMany()
                .HasForeignKey(f => f.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasIndex(f => new { f.SessionId, f.UserId })
                .IsUnique();

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Session)
                .WithMany()
                .HasForeignKey(n => n.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Request)
                .WithMany()
                .HasForeignKey(m => m.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Session)
                .WithOne()
                .HasForeignKey<Payment>(p => p.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payment>().Property(p => p.Amount).HasPrecision(12, 2);
            modelBuilder.Entity<Payment>().Property(p => p.MentorShare).HasPrecision(12, 2);
            modelBuilder.Entity<Payment>().Property(p => p.PlatformShare).HasPrecision(12, 2);
        }
    }
}