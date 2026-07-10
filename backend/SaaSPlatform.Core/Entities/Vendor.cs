using System;
using System.Collections.Generic;

namespace SaaSPlatform.Core.Entities
{
    public class Vendor
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public decimal TotalOutstandingCredit { get; set; }
        public decimal TotalDepositBalance { get; set; }
        public List<VendorDeposit> Deposits { get; set; } = new();
    }
}