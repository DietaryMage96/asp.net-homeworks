using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace BLL.DTO
{
    public class CreateMovieDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ShortDescription { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int ReleaseYear { get; set; }
        public double Rating { get; set; }
        public string Genre { get; set; } = string.Empty;
        public string PosterUrl { get; set; } = string.Empty;
        public string FilmUrl { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public SubscriptionTier RequiredTier { get; set; } = SubscriptionTier.Free;

    }
}
