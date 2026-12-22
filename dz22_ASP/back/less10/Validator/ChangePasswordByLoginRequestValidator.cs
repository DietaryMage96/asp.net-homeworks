using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class ChangePasswordByLoginRequestValidator : AbstractValidator<ChangePasswordByLoginRequest>
    {
        public ChangePasswordByLoginRequestValidator()
        {
            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Login is required.")
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Login cannot contain only spaces.");

            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage("Current password is required.");

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("New password is required.");

            RuleFor(x => x.ConfirmNewPassword)
                .NotEmpty().WithMessage("New password confirmation is required.")
                .Equal(x => x.NewPassword).WithMessage("New passwords do not match.");
        }
    }
}
