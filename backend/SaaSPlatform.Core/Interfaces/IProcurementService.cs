using System.Collections.Generic;
using System.Threading.Tasks;
using SaaSPlatform.Core.Entities;

namespace SaaSPlatform.Core.Interfaces
{
    public interface IProcurementService
    {
        Task<GoodsReceipt> ReceiveGoodsAsync(GoodsReceipt receipt);
        Task<VendorDeposit> RegisterVendorDepositAsync(int vendorId, decimal amount, string referenceNumber, string remarks);
        Task<Vendor> GetVendorDetailsAsync(int vendorId);
        Task<List<Vendor>> GetAllVendorsAsync();
        Task<List<GoodsReceipt>> GetAllGoodsReceiptsAsync();
        Task<List<PurchaseOrder>> GetAllPurchaseOrdersAsync();
        Task<List<VendorDeposit>> GetVendorDepositsAsync(int vendorId);
        Task DeductVendorDepositAsync(int vendorId, decimal amount);
    }
}