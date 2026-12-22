using Bll.DTO;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace BLL.DTO
{
    public class MovieDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int ReleaseYear { get; set; }
        public double Rating { get; set; }
        public string Genre { get; set; } = string.Empty;
        public string PosterUrl { get; set; } = string.Empty;
        public string FilmUrl { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public bool IsPublished { get; set; } = false;
        public List<MovieCommentDto> Comments { get; set; } = new();
        public SubscriptionTier RequiredTier { get; set; } = SubscriptionTier.Free;
        public int? TmdbId { get; set; }
    }
}
