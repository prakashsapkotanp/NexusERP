using System;
using System.Collections.Generic;

namespace SaaSPlatform.Core.Entities
{
    public class Voucher
    {
        public int Id { get; set; }
        public string VoucherNumber { get; set; } = string.Empty;
        public DateTime VoucherDate { get; set; } = DateTime.UtcNow;
        public string Description { get; set; } = string.Empty;
        public string SourceTransactionType { get; set; } = string.Empty;
        public string SourceTransactionId { get; set; } = string.Empty;
        public string FiscalYear { get; set; } = string.Empty;
        public List<VoucherLine> Lines { get; set; } = new();
    }

    public class VoucherLine
    {
        public int Id { get; set; }
        public int VoucherId { get; set; }
        public Voucher? Voucher { get; set; }
        public int AccountId { get; set; }
        public Account? Account { get; set; }
        public decimal DebitAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public string Remarks { get; set; } = string.Empty;
    }
}