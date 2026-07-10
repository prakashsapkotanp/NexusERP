using System.Collections.Generic;
using System.Threading.Tasks;
using SaaSPlatform.Core.Entities;

namespace SaaSPlatform.Core.Interfaces
{
    public interface IStockService
    {
        Task<Warehouse> CreateWarehouseAsync(Warehouse warehouse);
        Task<List<Warehouse>> GetAllWarehousesAsync();
        Task<Product> CreateProductAsync(Product product);
        Task<List<Product>> GetAllProductsAsync();
        Task<StockTransfer> TransferStockAsync(StockTransfer transfer);
        Task<List<StockTransfer>> GetTransferHistoryAsync();
    }
}