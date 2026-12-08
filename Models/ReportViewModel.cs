namespace SmartMatchMVC.Models
{
    public class MentorRating
    {
        public string MentorName { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int FeedbackCount { get; set; }
    }

    public class ReportViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalMentees { get; set; }
        public int TotalMentors { get; set; }
        public int SuspendedUsers { get; set; }

        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int AcceptedRequests { get; set; }
        public int RejectedRequests { get; set; }

        public int TotalMatches { get; set; }
        public int ActiveMentorships { get; set; }

        public int ScheduledSessions { get; set; }
        public int CompletedSessions { get; set; }
        public int CancelledSessions { get; set; }

        public int TotalFeedback { get; set; }
        public double OverallAverageRating { get; set; }

        public List<MentorRating> MentorRatings { get; set; } = new();
    }
}