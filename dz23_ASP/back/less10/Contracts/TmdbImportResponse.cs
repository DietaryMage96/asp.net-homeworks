namespace less10.Contracts
{
    public class TmdbImportResponse
    {
        public bool AlreadyImported { get; set; }
        public string Message { get; set; } = string.Empty;
        public MovieResponse Movie { get; set; } = null!;
    }
}
