using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("MealAttendances")]
    public class MealAttendance
    {
        [Key]
        public int AttendanceID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int MealID { get; set; }

        public bool WillAttend { get; set; }

        public DateTime MarkedAt { get; set; } = DateTime.Now;

        public bool? ActuallyAttended { get; set; }

        [ForeignKey(nameof(UserID))]
        public User? User { get; set; }

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }
    }
}
