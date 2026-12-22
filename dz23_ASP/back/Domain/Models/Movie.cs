namespace Domain.Models
{
    public class Movie
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ShortDescription { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int ReleaseYear { get; set; }
        public double Rating { get; set; }
        public string Genre { get; set; }
        public string PosterUrl { get; set; }
        public string FilmUrl { get; set; }
        public string Country { get; set; }
        public bool IsPublished { get; set; } = false;
        public List<MovieComment> Comments { get; set; }

        public string? UserId { get; set; }
        public User? User { get; set; }

        public SubscriptionTier RequiredTier { get; set; } = SubscriptionTier.Free;

        public List<MovieSession> Sessions { get; set; } = new();

        public int? TmdbId { get; set; }
    }
}
