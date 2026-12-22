using AutoMapper;
using Bll.Commands.SubscriptionCommands;
using Bll.Queries.SubscriptionQueries;
using Bll.Services;
using FluentValidation;
using less10.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubscriptionController(
        IMediator _mediator,
        IMapper _mapper,
        StripePaymentService _stripeService) : ControllerBase
    {
        [AllowAnonymous]
        [HttpGet("plans")]
        public async Task<ActionResult<List<SubscriptionPlanResponse>>> GetPlans()
        {
            var query = new GetSubscriptionPlansQuery();
            var plans = await _mediator.Send(query);
            return Ok(_mapper.Map<List<SubscriptionPlanResponse>>(plans));
        }

        [Authorize]
        [HttpGet("my")]
        public async Task<ActionResult<UserSubscriptionResponse>> GetMySubscription()
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var query = new GetMySubscriptionQuery { UserId = userId };
            var dto = await _mediator.Send(query);
            return Ok(_mapper.Map<UserSubscriptionResponse>(dto));
        }

        [Authorize]
        [HttpPost("subscribe")]
        public async Task<ActionResult<UserSubscriptionResponse>> Subscribe(
            [FromBody] SubscribeRequest request,
            [FromServices] IValidator<SubscribeRequest> validator)
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return BadRequest(validation.Errors);
            }

            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var command = new SubscribeCommand
            {
                UserId = userId,
                PlanId = request.PlanId
            };
            var result = await _mediator.Send(command);

            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(_mapper.Map<UserSubscriptionResponse>(result.Data));
        }

        [Authorize]
        [HttpPost("checkout")]
        public async Task<IActionResult> CreateCheckout([FromBody] SubscribeRequest request)
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var clientUrl = Request.Headers.Origin.FirstOrDefault() ?? "http://localhost:5173";
            var result = await _stripeService.CreateCheckoutSessionAsync(userId, request.PlanId, clientUrl);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return Ok(new { checkoutUrl = result.Data });
        }

        [Authorize]
        [HttpPost("confirm-session")]
        public async Task<ActionResult<UserSubscriptionResponse>> ConfirmSession([FromQuery] string sessionId)
        {
            var result = await _stripeService.ConfirmSessionAsync(sessionId);
            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return Ok(_mapper.Map<UserSubscriptionResponse>(result.Data));
        }

        [AllowAnonymous]
        [HttpPost("webhook")]
        public async Task<IActionResult> StripeWebhook()
        {
            using var reader = new StreamReader(HttpContext.Request.Body);
            var json = await reader.ReadToEndAsync();
            var signature = Request.Headers["Stripe-Signature"].ToString();

            var handled = await _stripeService.HandleWebhookAsync(json, signature);
            return handled ? Ok() : BadRequest();
        }
    }
}
