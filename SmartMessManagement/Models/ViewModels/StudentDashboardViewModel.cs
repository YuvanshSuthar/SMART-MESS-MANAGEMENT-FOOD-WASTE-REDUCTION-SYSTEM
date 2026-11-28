namespace SmartMessManagement.Models.ViewModels
{
    public class StudentDashboardViewModel
    {
        public string UserName { get; set; } = string.Empty;
        public List<Meal> TodayMeals { get; set; } = new();
        public List<Meal> UpcomingMeals { get; set; } = new();
        public List<MealAttendance> MyAttendance { get; set; } = new();
        public List<MealRating> RecentRatings { get; set; } = new();
        public int UnreadNotifications { get; set; }
        public List<Notification> Notifications { get; set; } = new();
        public List<MenuItem> TodayMenuItems { get; set; } = new();
    }
}
