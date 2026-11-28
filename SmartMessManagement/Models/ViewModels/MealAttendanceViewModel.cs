using System.ComponentModel.DataAnnotations;

namespace SmartMessManagement.Models.ViewModels
{
    public class MealAttendanceViewModel
    {
        public int MealID { get; set; }
        public string MealName { get; set; } = string.Empty;
        public DateTime MealDate { get; set; }
        public string? MenuDescription { get; set; }
        public bool WillAttend { get; set; }
        public string PortionSize { get; set; } = "Medium";
        public List<MenuItem> MenuItems { get; set; } = new();
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
    }
}
