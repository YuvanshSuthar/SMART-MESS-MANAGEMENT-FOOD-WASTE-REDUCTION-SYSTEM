
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("Meals")]
    public class Meal
    {
        [Key]
        public int MealID { get; set; }

        [Required]
        [StringLength(50)]
        public string MealName { get; set; } = string.Empty;

        public DateTime MealDate { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        [StringLength(500)]
        public string? MenuDescription { get; set; }

        public int TotalBookings { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
