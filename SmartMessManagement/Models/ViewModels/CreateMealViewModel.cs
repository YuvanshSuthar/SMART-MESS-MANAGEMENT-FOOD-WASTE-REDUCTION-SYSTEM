using System.ComponentModel.DataAnnotations;

namespace SmartMessManagement.Models.ViewModels
{
    public class CreateMealViewModel
    {
        [Required]
        [StringLength(50)]
        public string MealName { get; set; } = string.Empty;

        [Required]
        public DateTime MealDate { get; set; } = DateTime.Today;

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [StringLength(500)]
        public string? MenuDescription { get; set; }

        public List<CreateMenuItemViewModel> MenuItems { get; set; } = new();
    }

    public class CreateMenuItemViewModel
    {
        [Required]
        [StringLength(100)]
        public string DishName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Category { get; set; }

        public int? Calories { get; set; }

        public decimal? Protein { get; set; }

        public bool IsVegetarian { get; set; } = true;
    }
}
