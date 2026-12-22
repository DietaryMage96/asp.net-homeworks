using Domain.Models;
using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class UpdateMovieSuggestionStatusRequestValidator : AbstractValidator<UpdateMovieSuggestionStatusRequest>
    {
        public UpdateMovieSuggestionStatusRequestValidator()
        {
            RuleFor(x => x.Status)
                .Must(s => s == MovieSuggestionStatus.Approved || s == MovieSuggestionStatus.Rejected)
                .WithMessage("Status must be either 'Approved' or 'Rejected'.");
        }
    }
}
