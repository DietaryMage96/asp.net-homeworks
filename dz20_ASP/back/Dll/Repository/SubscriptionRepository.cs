using Dll.Context;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Repository
{
    public class SubscriptionRepository(AppDbContext _context) : ISubscriptionRepository
    {
        public async Task<List<SubscriptionPlan>> GetAllPlansAsync()
        {
            return await _context.SubscriptionPlans
                .OrderBy(p => p.Tier)
                .ToListAsync();
        }

        public async Task<SubscriptionPlan?> GetPlanByIdAsync(int planId)
        {
            return await _context.SubscriptionPlans
                .FirstOrDefaultAsync(p => p.Id == planId);
        }

        public async Task<UserSubscription?> GetByUserIdAsync(string userId)
        {
            return await _context.UserSubscriptions
                .Include(s => s.SubscriptionPlan)
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task AddUserSubscriptionAsync(UserSubscription subscription)
        {
            await _context.UserSubscriptions.AddAsync(subscription);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateUserSubscriptionAsync(UserSubscription subscription)
        {
            _context.UserSubscriptions.Update(subscription);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Movie>> GetAvailableMoviesAsync(SubscriptionTier maxTier)
        {
            return await _context.Movies
                .Where(m => m.IsPublished && m.RequiredTier <= maxTier)
                .Include(m => m.Comments)
                .ToListAsync();
        }
    }
}
