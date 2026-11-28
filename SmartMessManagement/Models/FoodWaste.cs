using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("FoodWaste")]
    public class FoodWaste
    {
        [Key]
        public int WasteID { get; set; }

        [Required]
        public int MealID { get; set; }

        [Required]
        [StringLength(100)]
        public string FoodItem { get; set; } = string.Empty;

        [Column(TypeName = "decimal(10,2)")]
        public decimal QuantityPrepared { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal QuantityServed { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal QuantityWasted { get; set; }

        public DateTime WasteDate { get; set; }

        [Required]
        public int RecordedBy { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }

        [ForeignKey(nameof(RecordedBy))]
        public User? RecordedByUser { get; set; }
    }
}
