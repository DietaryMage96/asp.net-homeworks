using Domain.Models;
using System.ComponentModel.DataAnnotations;

namespace less10.Contracts
{
    public class CreateMovieRequest
    {
        [Required(ErrorMessage = "Movie title is required.")]
        [MaxLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Movie description is required.")]
        [MaxLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
        public string Description { get; set; } = string.Empty;

        [MaxLength(300, ErrorMessage = "Short description cannot exceed 300 characters.")]
        public string? ShortDescription { get; set; } = string.Empty;

        [Range(1, 1000, ErrorMessage = "Duration must be greater than 0 minutes.")]
        public int DurationMinutes { get; set; }

        [Range(1888, 2100, ErrorMessage = "Release year must be between 1888 and 2100.")]
        public int ReleaseYear { get; set; }

        [Range(0, 10, ErrorMessage = "Rating must be between 0 and 10.")]
        public double Rating { get; set; }

        [Required(ErrorMessage = "Genre is required.")]
        [MaxLength(100, ErrorMessage = "Genre must not exceed 100 characters.")]
        public string Genre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Poster URL is required.")]
        [MaxLength(500, ErrorMessage = "Poster URL must not exceed 500 characters.")]
        [Url(ErrorMessage = "Invalid poster URL.")]
        public string PosterUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Film URL is required.")]
        [MaxLength(500, ErrorMessage = "Film URL must not exceed 500 characters.")]
        [Url(ErrorMessage = "Invalid film URL.")]
        public string FilmUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required.")]
        [MaxLength(100, ErrorMessage = "Country must not exceed 100 characters.")]
        public string Country { get; set; } = string.Empty;
    }
}
