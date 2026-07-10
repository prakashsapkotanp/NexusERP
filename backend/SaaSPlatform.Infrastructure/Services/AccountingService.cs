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
    public class AccountingService : IAccountingService
    {
        private readonly TenantDbContext _dbContext;
        public AccountingService(TenantDbContext dbContext) { _dbContext = dbContext; }
        private async Task EnsureDatabaseCreatedAsync() { await _dbContext.Database.EnsureCreatedAsync(); }

        public async Task<Account> CreateAccountAsync(Account account)
        {
            await EnsureDatabaseCreatedAsync();
            _dbContext.Accounts.Add(account);
            await _dbContext.SaveChangesAsync();
            return account;
        }

        public async Task<List<Account>> GetAllAccountsAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Accounts.ToListAsync();
        }

        public async Task<Voucher> CreateVoucherAsync(Voucher voucher)
        {
            await EnsureDatabaseCreatedAsync();
            _dbContext.Vouchers.Add(voucher);
            await _dbContext.SaveChangesAsync();
            return voucher;
        }

        public async Task<List<Voucher>> GetAllVouchersAsync()
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Vouchers.Include(v => v.Lines).ThenInclude(l => l.Account).ToListAsync();
        }

        public async Task<List<Voucher>> GetVouchersByFiscalYearAsync(string fiscalYear)
        {
            await EnsureDatabaseCreatedAsync();
            return await _dbContext.Vouchers.Include(v => v.Lines).ThenInclude(l => l.Account)
                .Where(v => v.FiscalYear.Equals(fiscalYear, StringComparison.OrdinalIgnoreCase)).ToListAsync();
        }

        private async Task<Account> GetOrCreateAccountAsync(string code, string name, string type)
        {
            var account = await _dbContext.Accounts.FirstOrDefaultAsync(a => a.Code == code);
            if (account == null)
            {
                account = new Account { Code = code, Name = name, AccountType = type, CurrentBalance = 0 };
                _dbContext.Accounts.Add(account);
                await _dbContext.SaveChangesAsync();
            }
            return account;
        }

        private async Task<(string calendar, string fiscalYearMonth)> GetTenantSettingsAsync()
        {
            var tenant = await _dbContext.Tenants.FirstOrDefaultAsync();
            if (tenant != null) return (tenant.CalendarSystem, tenant.FiscalYearStartMonth);
            return ("AD", "January");
        }

        public async Task<Voucher> GenerateVoucherForInvoiceAsync(Invoice invoice)
        {
            await EnsureDatabaseCreatedAsync();
            var settings = await GetTenantSettingsAsync();
            var fy = FiscalYearHelper.GetFiscalYear(invoice.InvoiceDate, settings.calendar, settings.fiscalYearMonth);

            var arAccount = await GetOrCreateAccountAsync("1200", "Accounts Receivable", "Asset");
            var salesAccount = await GetOrCreateAccountAsync("4000", "Sales Revenue", "Revenue");
            var taxAccount = await GetOrCreateAccountAsync("2200", "Tax Payable", "Liability");

            var voucher = new Voucher
            {
                VoucherNumber = $"JV-INV-{invoice.Id}",
                VoucherDate = invoice.InvoiceDate,
                Description = $"Consolidated sales voucher for Invoice #{invoice.InvoiceNumber}",
                SourceTransactionType = "Invoice",
                SourceTransactionId = invoice.Id.ToString(),
                FiscalYear = fy
            };

            decimal salesRevenueAmount = invoice.NetTotal - invoice.TotalTaxAmount;
            voucher.Lines.Add(new VoucherLine { AccountId = arAccount.Id, DebitAmount = invoice.NetTotal, CreditAmount = 0, Remarks = "Debit Accounts Receivable" });
            if (salesRevenueAmount > 0) voucher.Lines.Add(new VoucherLine { AccountId = salesAccount.Id, DebitAmount = 0, CreditAmount = salesRevenueAmount, Remarks = "Credit Sales Revenue" });
            if (invoice.TotalTaxAmount > 0) voucher.Lines.Add(new VoucherLine { AccountId = taxAccount.Id, DebitAmount = 0, CreditAmount = invoice.TotalTaxAmount, Remarks = "Credit Tax Payable" });

            arAccount.CurrentBalance += invoice.NetTotal;
            salesAccount.CurrentBalance += salesRevenueAmount;
            taxAccount.CurrentBalance += invoice.TotalTaxAmount;

            _dbContext.Vouchers.Add(voucher);
            await _dbContext.SaveChangesAsync();
            return voucher;
        }

        public async Task<Voucher> GenerateVoucherForGoodsReceiptAsync(GoodsReceipt receipt)
        {
            await EnsureDatabaseCreatedAsync();
            var settings = await GetTenantSettingsAsync();
            var fy = FiscalYearHelper.GetFiscalYear(receipt.ReceiptDate, settings.calendar, settings.fiscalYearMonth);

            var invAccount = await GetOrCreateAccountAsync("1300", "Inventory Store", "Asset");
            var apAccount = await GetOrCreateAccountAsync("2010", "Accounts Payable", "Liability");

            var voucher = new Voucher
            {
                VoucherNumber = $"JV-GRN-{receipt.Id}",
                VoucherDate = receipt.ReceiptDate,
                Description = $"Consolidated procurement voucher for Goods Receipt #{receipt.Id}",
                SourceTransactionType = "GoodsReceipt",
                SourceTransactionId = receipt.Id.ToString(),
                FiscalYear = fy
            };

            voucher.Lines.Add(new VoucherLine { AccountId = invAccount.Id, DebitAmount = receipt.TotalAmount, CreditAmount = 0, Remarks = "Debit Inventory" });
            voucher.Lines.Add(new VoucherLine { AccountId = apAccount.Id, DebitAmount = 0, CreditAmount = receipt.TotalAmount, Remarks = "Credit Accounts Payable" });

            invAccount.CurrentBalance += receipt.TotalAmount;
            apAccount.CurrentBalance += receipt.TotalAmount;

            _dbContext.Vouchers.Add(voucher);
            await _dbContext.SaveChangesAsync();
            return voucher;
        }
    }
}