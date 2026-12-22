using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class CreateMovieSessionRequestValidator : AbstractValidator<CreateMovieSessionRequest>
    {
        public CreateMovieSessionRequestValidator()
        {
            RuleFor(x => x.MovieId)
                .GreaterThan(0).WithMessage("Valid movie id is required.");

            RuleFor(x => x.HallName)
                .NotEmpty().WithMessage("Hall name is required.")
                .MaximumLength(100).WithMessage("Hall name must not exceed 100 characters.");

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("Price cannot be negative.");

            RuleFor(x => x.AvailableSeats)
                .GreaterThanOrEqualTo(0).WithMessage("Available seats cannot be negative.");

            RuleFor(x => x.StartsAt)
                .GreaterThan(DateTime.Now).WithMessage("Session start time must be in the future.");
        }
    }
}
