namespace SmartMessManagement.Models.ViewModels
{
    public class StaffDashboardViewModel
    {
        public List<Meal> TodayMeals { get; set; } = new();
        public int TodayAttendanceCount { get; set; }
        public int TodayExpectedCount { get; set; }
        public List<FoodWaste> RecentWasteRecords { get; set; } = new();
        public decimal TotalFoodPreparedToday { get; set; }
        public decimal TotalFoodWastedToday { get; set; }
        public decimal TotalFoodServedToday { get; set; }
    }
}
