namespace UniPath.Models.ViewModels
{
    public class StudentDashboardViewModel
    {
        public string StudentName { get; set; } = "Student";
        public string MajorName { get; set; } = "Not specified";
        public int? CompletedHours { get; set; }
        public int? GraduationYear { get; set; }

        // التيم المعتمد
        public bool HasTeam { get; set; }
        public string? TeamName { get; set; }
        public string? ProjectTitle { get; set; }
        public List<string> TeamMembers { get; set; } = new();

        // الفرصة / الشركة المعتمدة
        public bool HasAcceptedInternship { get; set; }
        public string? AcceptedInternshipTitle { get; set; }
        public string? AcceptedCompanyName { get; set; }
        public string? AcceptedStatus { get; set; }

        // التوصيات (اختياري/مبدئي)
        public int RecommendedTeammatesCount { get; set; }
        public int RecommendedInternshipsCount { get; set; }
    }
}