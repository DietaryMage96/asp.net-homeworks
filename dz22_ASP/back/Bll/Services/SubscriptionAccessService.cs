using Dll.Repository;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Services
{
    public class SubscriptionAccessService(ISubscriptionRepository _subscriptionRepository)
    {
        public async Task<SubscriptionTier> GetUserActiveTierAsync(string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return SubscriptionTier.Free;
            }

            var sub = await _subscriptionRepository.GetByUserIdAsync(userId);
            if (sub?.SubscriptionPlan == null)
            {
                return SubscriptionTier.Free;
            }

            if (sub.SubscriptionPlan.Tier == SubscriptionTier.Free)
            {
                return SubscriptionTier.Free;
            }

            if (sub.EndDateUtc <= DateTime.UtcNow)
            {
                return SubscriptionTier.Free;
            }

            return sub.SubscriptionPlan.Tier;
        }
    }
}
