using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class UserProfileDto
    {
        public string Id { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string FavoriteGenre { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string PhotoPath { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
    }
}
