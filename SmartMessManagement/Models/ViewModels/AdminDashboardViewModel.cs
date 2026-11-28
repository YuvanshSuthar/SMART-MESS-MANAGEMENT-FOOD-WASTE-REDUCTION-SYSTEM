namespace SmartMessManagement.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalStaff { get; set; }
        public int MealsServedToday { get; set; }
        public decimal FoodPreparedToday { get; set; }
        public decimal FoodWastedToday { get; set; }
        public decimal FoodServedToday { get; set; }
        public decimal WastePercentageToday { get; set; }
        public decimal AverageMealRating { get; set; }
        public int TodayAttendance { get; set; }
        public List<DailyWasteData> WeeklyWasteData { get; set; } = new();
        public List<DailyWasteData> MonthlyWasteData { get; set; } = new();
        public List<DishRatingData> TopRatedDishes { get; set; } = new();
        public List<DishWasteData> MostWastedDishes { get; set; } = new();
        public List<Feedback> RecentFeedback { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
    }

    public class DailyWasteData
    {
        public DateTime Date { get; set; }
        public decimal Prepared { get; set; }
        public decimal Served { get; set; }
        public decimal Wasted { get; set; }
        public decimal WastePercentage { get; set; }
    }

    public class DishRatingData
    {
        public string DishName { get; set; } = string.Empty;
        public decimal AverageRating { get; set; }
        public int TotalRatings { get; set; }
    }

    public class DishWasteData
    {
        public string DishName { get; set; } = string.Empty;
        public decimal TotalWasted { get; set; }
        public decimal TotalPrepared { get; set; }
        public decimal WastePercentage { get; set; }
    }
}
