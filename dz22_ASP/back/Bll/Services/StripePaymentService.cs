using Bll.Commands.SubscriptionCommands;
using Bll.DTO;
using Bll.Queries.SubscriptionQueries;
using Dll.Context;
using Dll.Repository;
using Domain.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;
using Stripe.Checkout;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Services
{
    public class StripePaymentService
    {
        private readonly ISubscriptionRepository _subscriptionRepo;
        private readonly AppDbContext _context;
        private readonly IMediator _mediator;
        private readonly ILogger<StripePaymentService> _logger;
        private readonly string _webhookSecret;

        public StripePaymentService(
            ISubscriptionRepository subscriptionRepo,
            AppDbContext context,
            IMediator mediator,
            IConfiguration config,
            ILogger<StripePaymentService> logger)
        {
            _subscriptionRepo = subscriptionRepo;
            _context = context;
            _mediator = mediator;
            _logger = logger;
            _webhookSecret = config["Stripe:WebhookSecret"] ?? string.Empty;
            StripeConfiguration.ApiKey = config["Stripe:SecretKey"];
        }

        public async Task<OperationResult<string>> CreateCheckoutSessionAsync(
            string userId, int planId, string clientUrl)
        {
            var plan = await _subscriptionRepo.GetPlanByIdAsync(planId);
            if (plan == null)
                return OperationResult<string>.Fail(404, "Subscription plan not found.");

            if (plan.Tier == SubscriptionTier.Free || plan.Price <= 0)
                return OperationResult<string>.Fail(400, "Free plan does not require Stripe payment.");

            var baseUrl = clientUrl.TrimEnd('/');
            var options = new SessionCreateOptions
            {
                Mode = "payment",
                SuccessUrl = $"{baseUrl}/?session_id={{CHECKOUT_SESSION_ID}}",
                CancelUrl = $"{baseUrl}/?canceled=true",
                Metadata = new Dictionary<string, string>
                {
                    ["userId"] = userId,
                    ["planId"] = plan.Id.ToString()
                },
                LineItems =
                [
                    new SessionLineItemOptions
                    {
                        Quantity = 1,
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "uah",
                            UnitAmount = (long)(plan.Price * 100),
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"Cinema {plan.Name} ({plan.DurationDays} днів)",
                                Description = plan.Description
                            }
                        }
                    }
                ]
            };

            var service = new SessionService();
            var session = await service.CreateAsync(options);

            _logger.LogInformation("Created Stripe session {SessionId} for user {UserId}, plan {PlanId}",
                session.Id, userId, planId);

            return OperationResult<string>.Ok(session.Url);
        }

        public async Task<OperationResult<UserSubscriptionDto>> ConfirmSessionAsync(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return OperationResult<UserSubscriptionDto>.Fail(400, "SessionId is required.");

            var service = new SessionService();
            Session session;
            try
            {
                session = await service.GetAsync(sessionId);
            }
            catch (StripeException ex)
            {
                _logger.LogWarning(ex, "Invalid Stripe session {SessionId}", sessionId);
                return OperationResult<UserSubscriptionDto>.Fail(400, "Invalid Stripe session.");
            }

            if (session.PaymentStatus != "paid")
                return OperationResult<UserSubscriptionDto>.Fail(400, "Payment is not completed yet.");

            if (!session.Metadata.TryGetValue("userId", out var userId) ||
                !session.Metadata.TryGetValue("planId", out var planIdStr) ||
                !int.TryParse(planIdStr, out var planId))
            {
                return OperationResult<UserSubscriptionDto>.Fail(400, "Missing payment metadata.");
            }

            bool alreadyProcessed = await _context.StripePaymentLogs
                .AnyAsync(x => x.SessionId == session.Id);

            if (alreadyProcessed)
            {
                _logger.LogInformation("Duplicate Stripe confirmation ignored for session {SessionId}", session.Id);
                var currentSub = await _mediator.Send(new GetMySubscriptionQuery { UserId = userId });
                return OperationResult<UserSubscriptionDto>.Ok(currentSub, "Payment already processed.");
            }

            var result = await _mediator.Send(new SubscribeCommand
            {
                UserId = userId,
                PlanId = planId
            });

            if (!result.Success || result.Data == null)
                return result;

            _context.StripePaymentLogs.Add(new StripePaymentLog
            {
                SessionId = session.Id,
                UserId = userId,
                PlanId = planId
            });
            await _context.SaveChangesAsync();

            _logger.LogInformation("Stripe payment confirmed for session {SessionId}, user {UserId}",
                session.Id, userId);

            return result;
        }

        public async Task<bool> HandleWebhookAsync(string json, string stripeSignature)
        {
            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, stripeSignature, _webhookSecret);
            }
            catch (StripeException ex)
            {
                _logger.LogWarning(ex, "Stripe webhook signature verification failed.");
                return false;
            }

            if (stripeEvent.Type == "checkout.session.completed" &&
                stripeEvent.Data.Object is Session session)
            {
                await ConfirmSessionAsync(session.Id);
            }

            return true;
        }
    }
}
