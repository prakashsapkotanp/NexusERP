using System;

namespace SaaSPlatform.Core.Entities
{
    public class TaxConfiguration
    {
        public int Id { get; set; }
        public string Region { get; set; } = string.Empty;
        public string ProductCategory { get; set; } = string.Empty;
        public decimal TaxRatePercentage { get; set; }
        public string TaxName { get; set; } = "VAT";
    }
}