namespace SmartMessManagement.Models.ViewModels
{
    public class ReportViewModel
    {
        public string ReportType { get; set; } = "Daily";
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-7);
        public DateTime EndDate { get; set; } = DateTime.Today;
        public List<DailyWasteData> DailyWaste { get; set; } = new();
        public List<DishRatingData> DishRatings { get; set; } = new();
        public List<DishWasteData> DishWaste { get; set; } = new();
        public List<Feedback> FeedbackList { get; set; } = new();
        public decimal TotalPrepared { get; set; }
        public decimal TotalServed { get; set; }
        public decimal TotalWasted { get; set; }
        public decimal OverallWastePercentage { get; set; }
        public bool HasData { get; set; }
    }
}
