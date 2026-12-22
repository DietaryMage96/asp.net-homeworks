using System.ComponentModel.DataAnnotations;

namespace less10.DTOs
{
    public class IdentityRegisterRequest
    {
        [Required(ErrorMessage = "Login is required.")]
        [MinLength(3, ErrorMessage = "Login must be at least 3 characters long.")]
        [MaxLength(50, ErrorMessage = "Login must not exceed 50 characters.")]
        public string Login { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [MaxLength(150, ErrorMessage = "Email must not exceed 150 characters.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Display name is required.")]
        [StringLength(30, MinimumLength = 3, ErrorMessage = "Display name must be between 3 and 30 characters.")]
        public string DisplayName { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        [MaxLength(100, ErrorMessage = "City must not exceed 100 characters.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Favorite genre is required.")]
        [MaxLength(50, ErrorMessage = "Favorite genre must not exceed 50 characters.")]
        public string FavoriteGenre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        public string Pass { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required.")]
        [Compare(nameof(Pass), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
