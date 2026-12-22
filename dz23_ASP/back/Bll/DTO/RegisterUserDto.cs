using System;
using System.Collections.Generic;
using System.Text;

namespace BLL.DTO
{
    public class RegisterUserDto
    {
        public string Login { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string FavoriteGenre { get; set; } = string.Empty;
        public string Pass { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
