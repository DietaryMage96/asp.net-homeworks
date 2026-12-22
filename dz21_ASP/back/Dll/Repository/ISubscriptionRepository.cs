using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Repository
{
    public interface ISubscriptionRepository
    {
        Task<List<SubscriptionPlan>> GetAllPlansAsync();
        Task<SubscriptionPlan?> GetPlanByIdAsync(int planId);
        Task<UserSubscription?> GetByUserIdAsync(string userId);
        Task AddUserSubscriptionAsync(UserSubscription subscription);
        Task UpdateUserSubscriptionAsync(UserSubscription subscription);
        Task<List<Movie>> GetAvailableMoviesAsync(SubscriptionTier maxTier);
    }
}
