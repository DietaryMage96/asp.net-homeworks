using System.ComponentModel.DataAnnotations;

namespace less10.Contracts
{
    public class ChangePasswordByLoginRequest
    {
        [Required(ErrorMessage = "Login is required.")]
        public string Login { get; set; } = string.Empty;

        [Required(ErrorMessage = "Current password is required.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password confirmation is required.")]
        [Compare(nameof(NewPassword), ErrorMessage = "New passwords do not match.")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
