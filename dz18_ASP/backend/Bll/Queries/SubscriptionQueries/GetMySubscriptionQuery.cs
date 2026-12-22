using Bll.DTO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Queries.SubscriptionQueries
{
    public class GetMySubscriptionQuery : IRequest<UserSubscriptionDto>
    {
        public string UserId { get; set; } = string.Empty;
    }
}
