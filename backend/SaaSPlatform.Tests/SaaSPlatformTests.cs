using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Helpers;
using SaaSPlatform.Core.Interfaces;
using SaaSPlatform.Infrastructure.Data;
using SaaSPlatform.Infrastructure.Services;
using Xunit;

namespace SaaSPlatform.Tests
{
    public class SaaSPlatformTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<TenantDbContext> _dbContextOptions;
        private readonly ITenantProvider _tenantProvider;

        public SaaSPlatformTests()
        {
            // Set up isolated SQLite in-memory connection
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _dbContextOptions = new DbContextOptionsBuilder<TenantDbContext>()
                .UseSqlite(_connection)
                .Options;

            // Mock Tenant Provider
            _tenantProvider = new TestTenantProvider();
            _tenantProvider.SetTenantId("test_tenant");
        }

        public void Dispose()
        {
            _connection.Close();
            _connection.Dispose();
        }

        private TenantDbContext CreateDbContext()
        {
            var db = new TenantDbContext(_dbContextOptions, _tenantProvider);
            db.Database.EnsureCreated();
            return db;
        }

        // --- Mock Tenant Provider ---
        private class TestTenantProvider : ITenantProvider
        {
            private string _tenantId = "test_tenant";
            public string GetTenantId() => _tenantId;
            public void SetTenantId(string tenantId) => _tenantId = tenantId;
        }

        // --- 1. Calendar Helper Tests ---
        [Fact]
        public void Test_CalendarHelper_AdToBsConversion()
        {
            // April 14, 2025 corresponds to Baishakh 1, 2082 BS
            var adDate = new DateTime(2025, 4, 14);
            string bsDate = CalendarHelper.ConvertToBs(adDate);
            Assert.Equal("2082-01-01", bsDate);
        }

        [Fact]
        public void Test_CalendarHelper_BsToAdConversion()
        {
            // Baishakh 1, 2082 BS corresponds to April 14, 2025 AD
            string bsDate = "2082-01-01";
            DateTime adDate = CalendarHelper.ConvertToAd(bsDate);
            Assert.Equal(new DateTime(2025, 4, 14), adDate.Date);
        }

        // --- 2. Fiscal Year Helper Tests ---
        [Fact]
        public void Test_FiscalYearHelper_NepaliFiscalYear()
        {
            // Prior to Mid-July (e.g. July 1, 2025), is previous Nepali Fiscal Cycle 2081/2082 BS
            var dateBefore = new DateTime(2025, 7, 1);
            string fyBefore = FiscalYearHelper.GetFiscalYear(dateBefore, "BS", "Mid-July");
            Assert.Equal("FY 2081/2082", fyBefore);

            // On/After Mid-July (e.g. July 20, 2025), is new Nepali Fiscal Cycle 2082/2083 BS
            var dateAfter = new DateTime(2025, 7, 20);
            string fyAfter = FiscalYearHelper.GetFiscalYear(dateAfter, "BS", "Mid-July");
            Assert.Equal("FY 2082/2083", fyAfter);
        }

        [Fact]
        public void Test_FiscalYearHelper_StandardFiscalYear()
        {
            var adDate = new DateTime(2025, 12, 1);
            string fy = FiscalYearHelper.GetFiscalYear(adDate, "AD", "January");
            Assert.Equal("FY 2025", fy);
        }

        // --- 3. Procurement Vendor Deposits & Automated Deductions ---
        [Fact]
        public async Task Test_Procurement_VendorDeposit_AutomatedDeduction()
        {
            using var db = CreateDbContext();

            // Auto seed a tenant config
            db.Tenants.Add(new Tenant { Id = "test_tenant", Name = "Test Tenant", CalendarSystem = "AD", FiscalYearStartMonth = "January" });

            // Add a vendor with some outstanding credit (accounts payable)
            var vendor = new Vendor { Name = "Test Vendor", ContactEmail = "vendor@test.com", TotalOutstandingCredit = 10000, TotalDepositBalance = 0 };
            db.Vendors.Add(vendor);
            await db.SaveChangesAsync();

            var accountingService = new AccountingService(db);
            var procurementService = new ProcurementService(db, accountingService);

            // Register deposit of Rs. 4000
            // Since outstanding credit is Rs. 10000, it should deduct Rs. 4000 from outstanding credit.
            // Outstanding credit becomes 6000, and deposit balance remains 0 (since it was fully utilized).
            var deposit = await procurementService.RegisterVendorDepositAsync(vendor.Id, 4000, "REF-1010", "Deposit trial");

            var updatedVendor = await procurementService.GetVendorDetailsAsync(vendor.Id);
            Assert.Equal(6000, updatedVendor.TotalOutstandingCredit);
            Assert.Equal(0, updatedVendor.TotalDepositBalance);
            Assert.True(deposit.IsDeducted);
        }

        // --- 4. Billing, Invoicing, Discounts, Taxation and Accounting Vouchers ---
        [Fact]
        public async Task Test_Billing_InvoiceCheckout_Discounts_Taxation_Vouchers()
        {
            using var db = CreateDbContext();

            // Seed Tenant, Warehouses, Products, and Tax Configs
            db.Tenants.Add(new Tenant { Id = "test_tenant", Name = "Test Tenant", CalendarSystem = "BS", FiscalYearStartMonth = "Mid-July", Region = "Bagmati" });

            var warehouse = new Warehouse { Name = "Main Warehouse", IsMainStore = true, Location = "Kathmandu" };
            db.Warehouses.Add(warehouse);

            var product = new Product { Name = "Clean Architecture Book", Sku = "BK-ARCH", Category = "Books", UnitPrice = 1000, WholesalePrice = 800, StockQuantity = 100 };
            db.Products.Add(product);

            var taxConfig = new TaxConfiguration { Region = "Bagmati", ProductCategory = "Books", TaxRatePercentage = 13, TaxName = "VAT" };
            db.TaxConfigurations.Add(taxConfig);

            await db.SaveChangesAsync();

            var accountingService = new AccountingService(db);
            var billingService = new BillingService(db, accountingService);

            // Create Invoice:
            // 5 units of product. Item-level discount = 10%.
            // Bill-level discount = 5%.
            var invoice = new Invoice
            {
                InvoiceNumber = "INV-Test-001",
                SaleType = "Retail",
                CustomerName = "Bimal Shrestha",
                CustomerType = "B2C",
                InvoiceDate = new DateTime(2025, 7, 20), // Mid-July 2025 corresponds to Shrawan 2082 (FY 2082/2083)
                BillLevelDiscountPercentage = 5,
                Items = new List<InvoiceItem>
                {
                    new InvoiceItem
                    {
                        ProductId = product.Id,
                        Quantity = 5,
                        ItemDiscountPercentage = 10
                    }
                }
            };

            var completedInvoice = await billingService.CreateInvoiceAsync(invoice);

            // Calculations verification:
            // Item Gross: 5 * 1000 = 5000.
            // Item Discount: 10% of 1000 = 100 per unit. Total item discount = 500.
            // Item taxable: 5000 - 500 = 4500.
            // Bill-level discount: 5% of 4500 = 225.
            // Tax amount (13% of item taxable): 4500 * 0.13 = 585.
            // Net Total = (4500 - 225) + 585 = 4860.
            Assert.Equal(5000, completedInvoice.SubTotal);
            Assert.Equal(500, completedInvoice.TotalItemDiscounts);
            Assert.Equal(225, completedInvoice.BillDiscountValue);
            Assert.Equal(585, completedInvoice.TotalTaxAmount);
            Assert.Equal(4860, completedInvoice.NetTotal);

            // Stock reduction check
            var updatedProduct = await db.Products.FindAsync(product.Id);
            Assert.Equal(95, updatedProduct!.StockQuantity); // 100 - 5

            // General Ledger voucher verification:
            // Double entry should post:
            // Dr Accounts Receivable = 4860
            // Cr Sales Revenue = 4275 (NetTotal - Tax, i.e., 4860 - 585 = 4275)
            // Cr Tax Payable = 585
            var vouchers = await accountingService.GetAllVouchersAsync();
            Assert.Single(vouchers);

            var saleVoucher = vouchers.First();
            Assert.Equal($"JV-INV-{completedInvoice.Id}", saleVoucher.VoucherNumber);
            Assert.Equal("FY 2082/2083", saleVoucher.FiscalYear); // Dynamic Nepali Fiscal Year verify!

            var arLine = saleVoucher.Lines.First(l => l.Account!.Code == "1200");
            var revLine = saleVoucher.Lines.First(l => l.Account!.Code == "4000");
            var taxLine = saleVoucher.Lines.First(l => l.Account!.Code == "2200");

            Assert.Equal(4860, arLine.DebitAmount);
            Assert.Equal(4275, revLine.CreditAmount);
            Assert.Equal(585, taxLine.CreditAmount);
        }

        // --- 5. Stock Multi-Warehouse & Direct Dispatch Override ---
        [Fact]
        public async Task Test_Stock_DirectDispatchOverride()
        {
            using var db = CreateDbContext();

            var sourceWh = new Warehouse { Name = "Central Store (Main)", IsMainStore = true };
            var destWh = new Warehouse { Name = "Lalitpur Outlet", IsMainStore = false };
            db.Warehouses.AddRange(sourceWh, destWh);

            var product = new Product { Name = "Mock Product", Category = "General", StockQuantity = 200 };
            db.Products.Add(product);
            await db.SaveChangesAsync();

            var stockService = new StockService(db);

            // Requisition Stock Transfer:
            // If it has 'direct dispatch' in remarks, override requisition flow and complete transfer immediately.
            var transferDirect = new StockTransfer
            {
                FromWarehouseId = sourceWh.Id,
                ToWarehouseId = destWh.Id,
                ProductId = product.Id,
                Quantity = 20,
                Remarks = "urgent direct dispatch to branch",
                IsDirectDispatch = false // Remarks text "direct dispatch" overrides this!
            };

            var completedTransfer = await stockService.TransferStockAsync(transferDirect);
            Assert.Equal("Completed", completedTransfer.Status);
            Assert.True(completedTransfer.IsDirectDispatch);
        }
    }
}
