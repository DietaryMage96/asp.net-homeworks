using Bll.DTO;
using Dll.Repository;
using Domain.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Commands.SubscriptionCommands
{
    public class SubscribeHandler(
        ISubscriptionRepository _repository,
        ILogger<SubscribeHandler> _logger) : IRequestHandler<SubscribeCommand, OperationResult<UserSubscriptionDto>>
    {
        public async Task<OperationResult<UserSubscriptionDto>> Handle(
            SubscribeCommand request,
            CancellationToken cancellationToken)
        {
            var plan = await _repository.GetPlanByIdAsync(request.PlanId);
            if (plan == null)
            {
                _logger.LogWarning("Plan {PlanId} not found for user {UserId}", request.PlanId, request.UserId);
                return OperationResult<UserSubscriptionDto>.Fail(404, "Subscription plan not found.");
            }

            var now = DateTime.UtcNow;
            var existing = await _repository.GetByUserIdAsync(request.UserId);

            bool isPaidActive = existing?.SubscriptionPlan != null
                && existing.SubscriptionPlan.Tier > SubscriptionTier.Free
                && existing.EndDateUtc > now;

            if (isPaidActive && plan.Tier < existing!.SubscriptionPlan!.Tier)
            {
                _logger.LogWarning("User {UserId} tried to downgrade from {Old} to {New}",
                    request.UserId, existing.SubscriptionPlan.Name, plan.Name);
                return OperationResult<UserSubscriptionDto>.Fail(400, "Cannot downgrade an active subscription.");
            }

            var newEndDate = plan.Tier == SubscriptionTier.Free
                ? DateTime.MaxValue
                : (isPaidActive ? existing!.EndDateUtc : now).AddDays(plan.DurationDays);

            if (existing == null)
            {
                existing = new UserSubscription
                {
                    UserId = request.UserId,
                    SubscriptionPlanId = plan.Id,
                    StartDateUtc = now,
                    EndDateUtc = newEndDate
                };
                await _repository.AddUserSubscriptionAsync(existing);
            }
            else
            {
                if (!isPaidActive) existing.StartDateUtc = now;
                existing.SubscriptionPlanId = plan.Id;
                existing.EndDateUtc = newEndDate;
                await _repository.UpdateUserSubscriptionAsync(existing);
            }

            _logger.LogInformation("User {UserId} subscribed to {Plan} until {EndDateUtc}",
                request.UserId, plan.Name, newEndDate);

            bool isFree = plan.Tier == SubscriptionTier.Free;
            return OperationResult<UserSubscriptionDto>.Ok(new UserSubscriptionDto
            {
                PlanId = plan.Id,
                PlanName = plan.Name,
                Tier = plan.Tier,
                Price = plan.Price,
                StartDateUtc = existing.StartDateUtc,
                EndDateUtc = isFree ? null : newEndDate,
                IsActive = true,
                DaysRemaining = isFree ? null : (newEndDate - now).Days
            });
        }
    }
}
