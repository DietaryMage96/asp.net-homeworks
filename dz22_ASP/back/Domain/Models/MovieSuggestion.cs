using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Models
{
    public class MovieSuggestion
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public MovieSuggestionStatus Status { get; set; } = MovieSuggestionStatus.Pending;

        public string UserId { get; set; } = string.Empty;
        public User User { get; set; } = null!;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public string? ReviewedByUserId { get; set; }
        public User? ReviewedByUser { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
    }
}
