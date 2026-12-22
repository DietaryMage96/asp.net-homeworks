using FluentValidation;
using less10.Contracts;
using less10.DTOs;

namespace less10.Validator
{
    public class IdentityRegisterRequestValidator : AbstractValidator<IdentityRegisterRequest>
    {
        public IdentityRegisterRequestValidator()
        {
            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Login is required.")
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Login cannot contain only spaces.")
                .Must(x => x != null && x.Trim().Length is >= 3 and <= 50)
                .WithMessage("Login must be between 3 and 50 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Invalid email format.");

            RuleFor(x => x.DisplayName)
                .NotEmpty().WithMessage("Display name is required.")
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Display name cannot contain only spaces.")
                .Must(x => x != null && x.Trim().Length is >= 3 and <= 30)
                .WithMessage("Display name must be between 3 and 30 characters.");

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required.")
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("City cannot contain only spaces.")
                .MaximumLength(100).WithMessage("City must not exceed 100 characters.");

            RuleFor(x => x.FavoriteGenre)
                .NotEmpty().WithMessage("Favorite genre is required.")
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Favorite genre cannot contain only spaces.")
                .MaximumLength(50).WithMessage("Favorite genre must not exceed 50 characters.");

            RuleFor(x => x.Pass)
                .NotEmpty().WithMessage("Password is required.");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty().WithMessage("Password confirmation is required.")
                .Equal(x => x.Pass).WithMessage("Passwords do not match.");
        }
    }
}
