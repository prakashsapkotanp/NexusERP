using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Interfaces;
using SaaSPlatform.Infrastructure.Data;

namespace SaaSPlatform.Infrastructure.Services
{
    public class ProcurementService : IProcurementService
    {
        private readonly TenantDbContext _dbContext;
        private readonly IAccountingService _accountingService;

        public static readonly Queue<(string TenantId, int GoodsReceiptId)> DirectReceiptsQueue = new();
        public static readonly object QueueLock = new();

        public ProcurementService(TenantDbContext dbContext, IAccountingService accountingService)
        {
            _dbContext = dbContext;
            _accountingService = accountingService;
        }

        private async Task EnsureDatabaseCreatedAsync() { await _dbContext.Database.EnsureCreatedAsync(); }

        public async Task<GoodsReceipt> ReceiveGoodsAsync(GoodsReceipt receipt)
        {
            await EnsureDatabaseCreatedAsync();
            var vendor = await _dbContext.Vendors.FindAsync(receipt.VendorId);
            if (vendor == null) throw new ArgumentException("Vendor not found");

            receipt.TotalAmount = receipt.Items.Sum(item => item.Quantity * item.UnitCost);
            _dbContext.GoodsReceipts.Add(receipt);
            await _dbContext.SaveChangesAsync();

            foreach (var item in receipt.Items)
            {
                var product = await _dbContext.Products.FindAsync(item.ProductId);
                if (product != null) product.StockQuantity += item.Quantity;
            }

            vendor.TotalOutstandingCredit += receipt.TotalAmount;

            if (vendor.TotalDepositBalance > 0)
            {
                decimal deduction = Math.Min(vendor.TotalOutstandingCredit, vendor.TotalDepositBalance);
                vendor.TotalOutstandingCredit -= deduction;
                vendor.TotalDepositBalance -= deduction;

                var activeDeposits = await _dbContext.VendorDeposits
                    .Where(d => d.VendorId == vendor.Id && !d.IsDeducted)
                    .OrderBy(d => d.DepositDate).ToListAsync();

                decimal tempDeduction = deduction;
                foreach (var deposit in activeDeposits)
                {
                    if (tempDeduction <= 0) break;
                    if (deposit.Amount <= tempDeduction)
                    {
                        deposit.IsDeducted = true;
                        tempDeduction -= deposit.Amount;
                    }
                    else
                    {
                        deposit.Amount -= tempDeduction;
                        tempDeduction = 0;
                    }
                }
            }

            await _dbContext.SaveChangesAsync();
            await _accountingService.GenerateVoucherForGoodsReceiptAsync(receipt);

            if (receipt.IsDirectReceipt || receipt.PurchaseOrderId == null)
            {
                var tenant = await _dbContext.Tenants.FirstOrDefaultAsync();
                string tenantId = tenant?.Id ?? "default";
                lock (QueueLock)
                {
                    DirectReceiptsQueue.Enqueue((tenantId, receipt.Id));
                }
            }

            return receipt;
        }

        public async Task<VendorDeposit> RegisterVendorDepositAsync(int vendorId, decimal amount, string referenceNumber, string remarks)
        {
            await EnsureDatabaseCreatedAsync();
            var vendor = await _dbContext.Vendors.FindAsync(vendorId);
            if (vendor == null) throw new ArgumentException("Vendor not found");

            var deposit = new VendorDeposit
            {
                VendorId = vendorId,
                Amount = amount,
                ReferenceNumber = referenceNumber,
                Remarks = remarks,
                DepositDate = DateTime.UtcNow,
                IsDeducted = false
            };
            _dbContext.VendorDeposits.Add(deposit);
            vendor.TotalDepositBalance += amount;

            if (vendor.TotalOutstandingCredit > 0)
            {
                decimal deduction = Math.Min(vendor.TotalOutstandingCredit, vendor.TotalDepositBalance);
                vendor.TotalOutstandingCredit -= deduction;
                vendor.TotalDepositBalance -= deduction;
                deposit.IsDeducted = (deposit.Amount <= deduction);
            }

            await _dbContext.SaveChangesAsync();
            return deposit;
        }

        public async Task DeductVendorDepositAsync(int vendorId, decimal amount)
        {
            await EnsureDatabaseCreatedAsync();
            var vendor = await _dbContext.Vendors.FindAsync(vendorId);
            if (vendor == null) throw new ArgumentException("Vendor not found");
            if (vendor.TotalDepositBalance < amount) throw new InvalidOperationException("Insufficient deposit balance");
            vendor.TotalDepositBalance -= amount;
            await _dbContext.SaveChangesAsync();
        }

        public async Task<Vendor> GetVendorDetailsAsync(int vendorId)
        {
            await EnsureDatabaseCreatedAsync();
            var vendor = await _dbContext.Vendors.Include(v => v.Deposits).FirstOrDefaultAsync(v => v.Id == vendorId);
            if (vendor == null) throw new ArgumentException("Vendor not found");
            return vendor;
        }

        public async Task<List<Vendor>> GetAllVendorsAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Vendors.ToListAsync();
        }

        public async Task<List<GoodsReceipt>> GetAllGoodsReceiptsAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.GoodsReceipts.Include(gr => gr.Vendor).Include(gr => gr.Warehouse)
                .Include(gr => gr.Items).ThenInclude(i => i.Product).ToListAsync();
        }

        public async Task<List<PurchaseOrder>> GetAllPurchaseOrdersAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.PurchaseOrders.Include(po => po.Vendor).Include(po => po.Items).ThenInclude(i => i.Product).ToListAsync();
        }

        public async Task<List<VendorDeposit>> GetVendorDepositsAsync(int vendorId)
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.VendorDeposits.Where(vd => vd.VendorId == vendorId).ToListAsync();
        }
    }
}