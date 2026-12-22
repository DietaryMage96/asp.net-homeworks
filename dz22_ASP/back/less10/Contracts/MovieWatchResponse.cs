using Domain.Models;

namespace less10.Contracts
{
    public class MovieWatchResponse
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string FilmUrl { get; set; } = string.Empty;
        public SubscriptionTier RequiredTier { get; set; }
    }
}
