
using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class UpdateMovieRequestValidator : AbstractValidator<UpdateMovieRequest>
    {
        public UpdateMovieRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Movie title is required")
                .MaximumLength(150).WithMessage("Title cannot exceed 150 characters");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters");

            RuleFor(x => x.ShortDescription)
                .MaximumLength(300).WithMessage("Short description cannot exceed 300 characters");

            RuleFor(x => x.DurationMinutes)
                .GreaterThan(0).WithMessage("Duration must be greater than 0 minutes.");

            RuleFor(x => x.ReleaseYear)
                .InclusiveBetween(1888, 2100).WithMessage("Release year must be between 1888 and 2100");

            RuleFor(x => x.Rating)
                .InclusiveBetween(0.0, 10.0).WithMessage("Rating must be between 0 and 10");

            RuleFor(x => x.Genre)
                .NotEmpty().WithMessage("Genre is required");

            RuleFor(x => x.PosterUrl)
                .NotEmpty().WithMessage("Poster URL is required")
                .Matches(@"^https?://").WithMessage("Poster URL must start with http:// or https://");

            RuleFor(x => x.FilmUrl)
                .NotEmpty().WithMessage("Film URL is required")
                .Matches(@"^https?://").WithMessage("Film URL must start with http:// or https://");
        }
    }
}
