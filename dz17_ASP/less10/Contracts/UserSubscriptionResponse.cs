using Domain.Models;

namespace less10.Contracts
{
    public class UserSubscriptionResponse
    {
        public int? PlanId { get; set; }
        public string PlanName { get; set; } = "Free";
        public SubscriptionTier Tier { get; set; }
        public decimal Price { get; set; }
        public DateTime? StartDateUtc { get; set; }
        public DateTime? EndDateUtc { get; set; }
        public bool IsActive { get; set; }
        public int? DaysRemaining { get; set; }
    }
}
