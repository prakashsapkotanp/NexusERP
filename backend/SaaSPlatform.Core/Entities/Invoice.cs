using System;
using System.Collections.Generic;

namespace SaaSPlatform.Core.Entities
{
    public class Invoice
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string SaleType { get; set; } = "Retail";
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerType { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
        public decimal BillLevelDiscountPercentage { get; set; }
        public decimal BillLevelDiscountAmount { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TotalItemDiscounts { get; set; }
        public decimal BillDiscountValue { get; set; }
        public decimal TotalTaxAmount { get; set; }
        public decimal NetTotal { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public List<InvoiceItem> Items { get; set; } = new();
    }

    public class InvoiceItem
    {
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public Invoice? Invoice { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal ItemDiscountPercentage { get; set; }
        public decimal ItemDiscountAmount { get; set; }
        public decimal TaxRatePercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal LineTotal { get; set; }
    }
}