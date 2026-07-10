using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Helpers;
using SaaSPlatform.Core.Interfaces;
using SaaSPlatform.Infrastructure.Data;

namespace SaaSPlatform.Infrastructure.Services
{
    public class BillingService : IBillingService
    {
        private readonly TenantDbContext _dbContext;
        private readonly IAccountingService _accountingService;

        public BillingService(TenantDbContext dbContext, IAccountingService accountingService)
        {
            _dbContext = dbContext;
            _accountingService = accountingService;
        }

        private async Task EnsureDatabaseCreatedAsync() { await _dbContext.Database.EnsureCreatedAsync(); }

        public async Task<Invoice> CreateInvoiceAsync(Invoice invoice)
        {
            await EnsureDatabaseCreatedAsync();
            var tenant = await _dbContext.Tenants.FirstOrDefaultAsync();
            string region = tenant?.Region ?? "Default";

            var productIds = invoice.Items.Select(i => i.ProductId).ToList();
            var products = await _dbContext.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

            foreach (var item in invoice.Items)
            {
                if (products.TryGetValue(item.ProductId, out var prod))
                {
                    item.Product = prod;
                    prod.StockQuantity -= item.Quantity;
                }
            }

            var taxConfigs = await _dbContext.TaxConfigurations.ToListAsync();
            CalculationHelper.RecalculateInvoice(invoice, region, taxConfigs);

            _dbContext.Invoices.Add(invoice);
            await _dbContext.SaveChangesAsync();

            await _accountingService.GenerateVoucherForInvoiceAsync(invoice);
            return invoice;
        }

        public async Task<List<Invoice>> GetAllInvoicesAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Invoices.Include(i => i.Items).ThenInclude(it => it.Product).ToListAsync();
        }

        public async Task<List<TaxConfiguration>> GetAllTaxConfigurationsAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.TaxConfigurations.ToListAsync();
        }

        public async Task<TaxConfiguration> CreateTaxConfigurationAsync(TaxConfiguration config)
        {
            await EnsureDatabaseCreatedAsync();
            _dbContext.TaxConfigurations.Add(config);
            await _dbContext.SaveChangesAsync();
            return config;
        }
    }
}