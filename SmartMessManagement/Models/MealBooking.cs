
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMessManagement.Models
{
    [Table("MealBookings")]
    public class MealBooking
    {
        [Key]
        public int BookingID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int MealID { get; set; }

        public DateTime BookingDate { get; set; }

        [Required]
        [StringLength(20)]
        public string BookingStatus { get; set; } = "Booked";

        [ForeignKey(nameof(UserID))]
        public User? User { get; set; }

        [ForeignKey(nameof(MealID))]
        public Meal? Meal { get; set; }
    }
}
