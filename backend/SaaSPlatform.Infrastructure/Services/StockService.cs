using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Interfaces;
using SaaSPlatform.Infrastructure.Data;

namespace SaaSPlatform.Infrastructure.Services
{
    public class StockService : IStockService
    {
        private readonly TenantDbContext _dbContext;
        public StockService(TenantDbContext dbContext) { _dbContext = dbContext; }
        private async Task EnsureDatabaseCreatedAsync() { await _dbContext.Database.EnsureCreatedAsync(); }

        public async Task<Warehouse> CreateWarehouseAsync(Warehouse warehouse)
        {
            await EnsureDatabaseCreatedAsync();
            _dbContext.Warehouses.Add(warehouse);
            await _dbContext.SaveChangesAsync();
            return warehouse;
        }

        public async Task<List<Warehouse>> GetAllWarehousesAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Warehouses.ToListAsync();
        }

        public async Task<Product> CreateProductAsync(Product product)
        {
            await EnsureDatabaseCreatedAsync();
            _dbContext.Products.Add(product);
            await _dbContext.SaveChangesAsync();
            return product;
        }

        public async Task<List<Product>> GetAllProductsAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Products.ToListAsync();
        }

        public async Task<StockTransfer> TransferStockAsync(StockTransfer transfer)
        {
            await EnsureDatabaseCreatedAsync();
            var product = await _dbContext.Products.FindAsync(transfer.ProductId);
            if (product == null) throw new ArgumentException("Product not found");

            if (transfer.IsDirectDispatch || transfer.Remarks.Contains("direct dispatch", StringComparison.OrdinalIgnoreCase))
            {
                transfer.IsDirectDispatch = true;
                if (string.IsNullOrWhiteSpace(transfer.Remarks)) transfer.Remarks = "direct dispatch";
                transfer.Status = "Completed";
            }
            else
            {
                transfer.Status = "Pending";
            }

            _dbContext.StockTransfers.Add(transfer);
            await _dbContext.SaveChangesAsync();
            return transfer;
        }

        public async Task<List<StockTransfer>> GetTransferHistoryAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.StockTransfers.Include(st => st.FromWarehouse).Include(st => st.ToWarehouse).Include(st => st.Product).ToListAsync();
        }
    }
}