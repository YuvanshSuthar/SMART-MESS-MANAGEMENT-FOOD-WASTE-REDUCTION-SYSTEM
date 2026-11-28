using System.ComponentModel.DataAnnotations;

namespace SmartMessManagement.Models.ViewModels
{
    public class FeedbackViewModel
    {
        [Required]
        public int MealID { get; set; }

        public string? MealName { get; set; }
        public DateTime? MealDate { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }

        [Required(ErrorMessage = "Please enter your feedback.")]
        [StringLength(1000)]
        public string Comment { get; set; } = string.Empty;
    }
}
