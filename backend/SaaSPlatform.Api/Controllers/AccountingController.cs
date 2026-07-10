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
    [Authorize(Policy = "AccountingPolicy")]
    public class AccountingController : ControllerBase
    {
        private readonly IAccountingService _accountingService;
        public AccountingController(IAccountingService accountingService) { _accountingService = accountingService; }

        [HttpGet("accounts")]
        public async Task<IActionResult> GetAllAccounts() { return Ok(await _accountingService.GetAllAccountsAsync()); }

        [HttpPost("accounts")]
        public async Task<IActionResult> CreateAccount([FromBody] Account account) { return Ok(await _accountingService.CreateAccountAsync(account)); }

        [HttpGet("vouchers")]
        public async Task<IActionResult> GetAllVouchers() { return Ok(await _accountingService.GetAllVouchersAsync()); }

        [HttpPost("vouchers")]
        public async Task<IActionResult> CreateVoucher([FromBody] Voucher voucher)
        {
            try { return Ok(await _accountingService.CreateVoucherAsync(voucher)); }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }

        [HttpGet("vouchers/fiscal/{fiscalYear}")]
        public async Task<IActionResult> GetVouchersByFiscalYear(string fiscalYear)
        {
            string decodedFy = Uri.UnescapeDataString(fiscalYear);
            return Ok(await _accountingService.GetVouchersByFiscalYearAsync(decodedFy));
        }
    }
}