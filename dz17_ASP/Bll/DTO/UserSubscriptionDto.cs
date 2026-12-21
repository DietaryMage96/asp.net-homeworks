using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class UserSubscriptionDto
    {
        public int? PlanId { get; set; }
        public string PlanName { get; set; } = "Free";
        public SubscriptionTier Tier { get; set; } = SubscriptionTier.Free;
        public decimal Price { get; set; }
        public DateTime? StartDateUtc { get; set; }
        public DateTime? EndDateUtc { get; set; }
        public bool IsActive { get; set; } = true;
        public int? DaysRemaining { get; set; }
    }
}
