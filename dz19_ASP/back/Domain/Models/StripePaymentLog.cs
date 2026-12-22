using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Models
{
    public class StripePaymentLog
    {
        public int Id { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public int PlanId { get; set; }
        public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
