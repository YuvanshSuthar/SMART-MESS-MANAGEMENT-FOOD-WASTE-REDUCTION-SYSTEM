using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("MealRatings")]
    public class MealRating
    {
        [Key]
        public int RatingID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int MenuItemID { get; set; }

        [Required]
        public int MealID { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        public DateTime RatedAt { get; set; } = DateTime.Now;

        [ForeignKey(nameof(UserID))]
        public User? User { get; set; }

        [ForeignKey(nameof(MenuItemID))]
        public MenuItem? MenuItem { get; set; }

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }
    }
}
