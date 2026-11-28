using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("PortionPreferences")]
    public class PortionPreference
    {
        [Key]
        public int PreferenceID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int MealID { get; set; }

        [Required]
        [StringLength(10)]
        public string PortionSize { get; set; } = "Medium";

        public DateTime SelectedAt { get; set; } = DateTime.Now;

        [ForeignKey(nameof(UserID))]
        public User? User { get; set; }

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }
    }
}
