using Domain.Models;

namespace less10.Contracts
{
    public class MovieSuggestionResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public MovieSuggestionStatus Status { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string CreatedByUserName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? ReviewedByUserId { get; set; }
        public string? ReviewedByUserName { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
    }
}
