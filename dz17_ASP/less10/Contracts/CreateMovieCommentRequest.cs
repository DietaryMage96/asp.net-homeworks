using System.ComponentModel.DataAnnotations;

namespace less10.Contracts
{
    public class CreateMovieCommentRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Invalid movie id.")]
        public int MovieId { get; set; }

        [Required(ErrorMessage = "Author name is required.")]
        [MaxLength(50, ErrorMessage = "Author name must not exceed 50 characters.")]
        public string AuthorName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Comment text is required.")]
        [MaxLength(1000, ErrorMessage = "Comment must not exceed 1000 characters.")]
        public string Text { get; set; } = string.Empty;
    }
}
