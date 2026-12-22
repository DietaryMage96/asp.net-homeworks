using Domain.Models;

namespace less10.Contracts
{
    public class MovieResponse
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
        public SubscriptionTier RequiredTier { get; set; } = SubscriptionTier.Free;
        public bool HasAccess { get; set; } = true;
        public List<MovieCommentResponse> Comments { get; set; } = new();
        public int? TmdbId { get; set; }
    }
}
