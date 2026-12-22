using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class CreateMovieSuggestionRequestValidator : AbstractValidator<CreateMovieSuggestionRequest>
    {
        public CreateMovieSuggestionRequestValidator()
        {
            RuleFor(x => x.Title)
                .Must(title => !string.IsNullOrWhiteSpace(title))
                .WithMessage("Movie title is required.")
                .Must(title =>
                {
                    var len = (title ?? string.Empty).Trim().Length;
                    return len >= 2 && len <= 100;
                })
                .When(x => !string.IsNullOrWhiteSpace(x.Title))
                .WithMessage("Movie title must contain between 2 and 100 characters after trimming.");
        }
    }
}
