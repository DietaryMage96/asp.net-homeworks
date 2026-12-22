using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class MovieSuggestionDto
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
