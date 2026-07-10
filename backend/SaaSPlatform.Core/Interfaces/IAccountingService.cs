using System.Collections.Generic;
using System.Threading.Tasks;
using SaaSPlatform.Core.Entities;

namespace SaaSPlatform.Core.Interfaces
{
    public interface IAccountingService
    {
        Task<Account> CreateAccountAsync(Account account);
        Task<List<Account>> GetAllAccountsAsync();
        Task<Voucher> CreateVoucherAsync(Voucher voucher);
        Task<Voucher> GenerateVoucherForInvoiceAsync(Invoice invoice);
        Task<Voucher> GenerateVoucherForGoodsReceiptAsync(GoodsReceipt receipt);
        Task<List<Voucher>> GetVouchersByFiscalYearAsync(string fiscalYear);
        Task<List<Voucher>> GetAllVouchersAsync();
    }
}