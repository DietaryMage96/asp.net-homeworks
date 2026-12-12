using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Models
{
    public class RefreshToken
    {
        public Guid Id { get; set; }
        public string TokenHash { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? RevokeAtUtc { get; set; }
        public string SecurityStamp { get; set; } = "";
        public string UserId { get; set; } = "";
        public User User { get; set; } = null;
    }
}
