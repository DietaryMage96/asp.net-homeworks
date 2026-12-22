using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class TmdbMovieDto
    {
        public int TmdbId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? Year { get; set; }
        public string Description { get; set; } = string.Empty;
        public string PosterUrl { get; set; } = string.Empty;
    }
}
