using Bll.DTO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Queries.SubscriptionQueries
{
    public class GetSubscriptionPlansQuery : IRequest<List<SubscriptionPlanDto>>
    {
    }
}
