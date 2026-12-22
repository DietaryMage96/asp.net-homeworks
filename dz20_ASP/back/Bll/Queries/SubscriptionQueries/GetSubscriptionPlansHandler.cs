using AutoMapper;
using Bll.DTO;
using Dll.Repository;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Queries.SubscriptionQueries
{
    public class GetSubscriptionPlansHandler(
        ISubscriptionRepository _repository,
        IMapper _mapper) : IRequestHandler<GetSubscriptionPlansQuery, List<SubscriptionPlanDto>>
    {
        public async Task<List<SubscriptionPlanDto>> Handle(
            GetSubscriptionPlansQuery request,
            CancellationToken cancellationToken)
        {
            var plans = await _repository.GetAllPlansAsync();
            return _mapper.Map<List<SubscriptionPlanDto>>(plans);
        }
    }
}
