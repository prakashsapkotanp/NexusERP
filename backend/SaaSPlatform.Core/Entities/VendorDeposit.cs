using System;

namespace SaaSPlatform.Core.Entities
{
    public class VendorDeposit
    {
        public int Id { get; set; }
        public int VendorId { get; set; }
        public Vendor? Vendor { get; set; }
        public decimal Amount { get; set; }
        public DateTime DepositDate { get; set; } = DateTime.UtcNow;
        public string ReferenceNumber { get; set; } = string.Empty;
        public bool IsDeducted { get; set; }
        public string Remarks { get; set; } = string.Empty;
    }
}