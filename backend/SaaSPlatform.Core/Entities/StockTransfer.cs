using System;

namespace SaaSPlatform.Core.Entities
{
    public class StockTransfer
    {
        public int Id { get; set; }
        public int FromWarehouseId { get; set; }
        public Warehouse? FromWarehouse { get; set; }
        public int ToWarehouseId { get; set; }
        public Warehouse? ToWarehouse { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        public int Quantity { get; set; }
        public DateTime TransferDate { get; set; } = DateTime.UtcNow;
        public string Remarks { get; set; } = string.Empty;
        public bool IsDirectDispatch { get; set; }
        public string Status { get; set; } = "Completed";
    }
}