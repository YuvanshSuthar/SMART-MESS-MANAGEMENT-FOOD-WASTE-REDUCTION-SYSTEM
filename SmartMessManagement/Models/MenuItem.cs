using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("MenuItems")]
    public class MenuItem
    {
        [Key]
        public int MenuItemID { get; set; }

        [Required]
        public int MealID { get; set; }

        [Required]
        [StringLength(100)]
        public string DishName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Category { get; set; }

        [StringLength(500)]
        public string? ImagePath { get; set; }

        public int? Calories { get; set; }

        [Column(TypeName = "decimal(5,1)")]
        public decimal? Protein { get; set; }

        public bool IsVegetarian { get; set; } = true;

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }
    }
}
