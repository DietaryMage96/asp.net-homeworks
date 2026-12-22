using FluentValidation;
using less10.Contracts;

namespace less10.Validator
{
    public class SubscribeRequestValidator : AbstractValidator<SubscribeRequest>
    {
        public SubscribeRequestValidator()
        {
            RuleFor(x => x.PlanId)
                .GreaterThan(0).WithMessage("PlanId must be greater than 0.");
        }
    }
}
