using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Interfaces;

namespace SaaSPlatform.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "BillingPolicy")]
    public class BillingController : ControllerBase
    {
        private readonly IBillingService _billingService;
        public BillingController(IBillingService billingService) { _billingService = billingService; }

        [HttpGet("invoices")]
        public async Task<IActionResult> GetAllInvoices() { return Ok(await _billingService.GetAllInvoicesAsync()); }

        [HttpPost("invoices")]
        public async Task<IActionResult> CreateInvoice([FromBody] Invoice invoice)
        {
            try { return Ok(await _billingService.CreateInvoiceAsync(invoice)); }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }

        [HttpGet("taxconfigs")]
        public async Task<IActionResult> GetAllTaxConfigurations() { return Ok(await _billingService.GetAllTaxConfigurationsAsync()); }

        [HttpPost("taxconfigs")]
        public async Task<IActionResult> CreateTaxConfiguration([FromBody] TaxConfiguration config)
        {
            try { return Ok(await _billingService.CreateTaxConfigurationAsync(config)); }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }
    }
}