using Bll.DTO;
using Dll.Repository;
using Domain.Models;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Queries.SubscriptionQueries
{
    public class GetMySubscriptionHandler(
        ISubscriptionRepository _repository) : IRequestHandler<GetMySubscriptionQuery, UserSubscriptionDto>
    {
        public async Task<UserSubscriptionDto> Handle(
            GetMySubscriptionQuery request,
            CancellationToken cancellationToken)
        {
            var sub = await _repository.GetByUserIdAsync(request.UserId);
            var now = DateTime.UtcNow;

            if (sub?.SubscriptionPlan == null ||
                (sub.SubscriptionPlan.Tier != SubscriptionTier.Free && sub.EndDateUtc <= now))
            {
                return new UserSubscriptionDto
                {
                    PlanId = sub?.SubscriptionPlan?.Tier == SubscriptionTier.Free ? sub.SubscriptionPlanId : null,
                    PlanName = "Free",
                    Tier = SubscriptionTier.Free,
                    Price = 0,
                    IsActive = true
                };
            }

            bool isFree = sub.SubscriptionPlan.Tier == SubscriptionTier.Free;

            return new UserSubscriptionDto
            {
                PlanId = sub.SubscriptionPlanId,
                PlanName = sub.SubscriptionPlan.Name,
                Tier = sub.SubscriptionPlan.Tier,
                Price = sub.SubscriptionPlan.Price,
                StartDateUtc = sub.StartDateUtc,
                EndDateUtc = isFree ? null : sub.EndDateUtc,
                IsActive = true,
                DaysRemaining = isFree ? null : (sub.EndDateUtc.Date - now.Date).Days
            };
        }
    }
}
