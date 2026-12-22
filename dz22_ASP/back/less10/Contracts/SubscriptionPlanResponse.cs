using Domain.Models;

namespace less10.Contracts
{
    public class SubscriptionPlanResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public SubscriptionTier Tier { get; set; }
        public decimal Price { get; set; }
        public int DurationDays { get; set; }
    }
}
