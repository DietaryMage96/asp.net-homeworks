using System.ComponentModel.DataAnnotations;

namespace less10.Contracts
{
    public class UpdateMovieCommentRequest
    {
        [Required(ErrorMessage = "Comment text is required.")]
        [MaxLength(1000, ErrorMessage = "Comment must not exceed 1000 characters.")]
        public string Text { get; set; } = string.Empty;
    }
}
