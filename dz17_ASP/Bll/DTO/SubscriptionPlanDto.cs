using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.DTO
{
    public class SubscriptionPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public SubscriptionTier Tier { get; set; }
        public decimal Price { get; set; }
        public int DurationDays { get; set; }
    }
}
