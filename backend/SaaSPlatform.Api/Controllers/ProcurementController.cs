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
    [Authorize(Policy = "ProcurementPolicy")]
    public class ProcurementController : ControllerBase
    {
        private readonly IProcurementService _procurementService;
        public ProcurementController(IProcurementService procurementService) { _procurementService = procurementService; }

        [HttpGet("vendors")]
        public async Task<IActionResult> GetAllVendors() { return Ok(await _procurementService.GetAllVendorsAsync()); }

        [HttpGet("vendors/{id}")]
        public async Task<IActionResult> GetVendorDetails(int id)
        {
            try { return Ok(await _procurementService.GetVendorDetailsAsync(id)); }
            catch (ArgumentException ex) { return NotFound(ex.Message); }
        }

        [HttpPost("vendors/deposits")]
        public async Task<IActionResult> RegisterVendorDeposit([FromBody] VendorDepositDto dto)
        {
            try { return Ok(await _procurementService.RegisterVendorDepositAsync(dto.VendorId, dto.Amount, dto.ReferenceNumber, dto.Remarks)); }
            catch (ArgumentException ex) { return BadRequest(ex.Message); }
        }

        [HttpGet("receipts")]
        public async Task<IActionResult> GetAllGoodsReceipts() { return Ok(await _procurementService.GetAllGoodsReceiptsAsync()); }

        [HttpPost("receipts")]
        public async Task<IActionResult> ReceiveGoods([FromBody] GoodsReceipt receipt)
        {
            try { return Ok(await _procurementService.ReceiveGoodsAsync(receipt)); }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }

        [HttpGet("pos")]
        public async Task<IActionResult> GetAllPurchaseOrders() { return Ok(await _procurementService.GetAllPurchaseOrdersAsync()); }
    }

    public class VendorDepositDto
    {
        public int VendorId { get; set; }
        public decimal Amount { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
    }
}