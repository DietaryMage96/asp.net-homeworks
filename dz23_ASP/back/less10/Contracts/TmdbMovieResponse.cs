namespace less10.Contracts
{
    public class TmdbMovieResponse
    {
        public int TmdbId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? Year { get; set; }
        public string Description { get; set; } = string.Empty;
        public string PosterUrl { get; set; } = string.Empty;
    }
}
