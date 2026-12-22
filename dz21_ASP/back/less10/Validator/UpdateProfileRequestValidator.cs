using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
    {
        public UpdateProfileRequestValidator()
        {
            RuleFor(x => x.DisplayName)
                .NotEmpty().WithMessage("Display name is required")
                .MinimumLength(3).MaximumLength(30);

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required")
                .MaximumLength(100);

            RuleFor(x => x.FavoriteGenre)
                .NotEmpty().WithMessage("Favorite genre is required")
                .MaximumLength(50);

            RuleFor(x => x.PhoneNumber)
                .MaximumLength(20);
        }
    }
}
