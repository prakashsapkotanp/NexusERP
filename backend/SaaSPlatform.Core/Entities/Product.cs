using System;

namespace SaaSPlatform.Core.Entities
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public decimal WholesalePrice { get; set; }
        public int StockQuantity { get; set; }
    }
}