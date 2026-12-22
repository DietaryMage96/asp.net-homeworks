using Bll.DTO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Commands.SubscriptionCommands
{
    public class SubscribeCommand : IRequest<OperationResult<UserSubscriptionDto>>
    {
        public string UserId { get; set; } = string.Empty;
        public int PlanId { get; set; }
    }
}
