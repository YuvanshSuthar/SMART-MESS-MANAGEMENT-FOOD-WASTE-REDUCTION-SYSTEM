using System.ComponentModel.DataAnnotations;

namespace SmartMessManagement.Models.ViewModels
{
    public class FoodWasteRecordViewModel
    {
        [Required]
        public int MealID { get; set; }

        [Required]
        [StringLength(100)]
        public string FoodItem { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 10000)]
        public decimal QuantityPrepared { get; set; }

        [Required]
        [Range(0, 10000)]
        public decimal QuantityServed { get; set; }

        [Required]
        [Range(0, 10000)]
        public decimal QuantityWasted { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        public string? MealName { get; set; }
        public DateTime? MealDate { get; set; }
        public List<Meal> AvailableMeals { get; set; } = new();
    }
}
