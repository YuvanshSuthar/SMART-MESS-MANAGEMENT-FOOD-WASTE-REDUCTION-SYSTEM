
using System.ComponentModel.DataAnnotations;

namespace SmartMessManagement.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter your email or ID.")]
        [Display(Name = "Email or ID")]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        [Required]
        public string Role { get; set; } = "Student";
    }
}
