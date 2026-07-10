using System.Collections.Generic;
using System.Threading.Tasks;
using SaaSPlatform.Core.Entities;

namespace SaaSPlatform.Core.Interfaces
{
    public interface IBillingService
    {
        Task<Invoice> CreateInvoiceAsync(Invoice invoice);
        Task<List<Invoice>> GetAllInvoicesAsync();
        Task<List<TaxConfiguration>> GetAllTaxConfigurationsAsync();
        Task<TaxConfiguration> CreateTaxConfigurationAsync(TaxConfiguration config);
    }
}