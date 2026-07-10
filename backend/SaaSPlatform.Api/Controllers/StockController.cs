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
    [Authorize(Policy = "StockPolicy")]
    public class StockController : ControllerBase
    {
        private readonly IStockService _stockService;
        public StockController(IStockService stockService) { _stockService = stockService; }

        [HttpGet("warehouses")]
        public async Task<IActionResult> GetAllWarehouses() { return Ok(await _stockService.GetAllWarehousesAsync()); }

        [HttpPost("warehouses")]
        public async Task<IActionResult> CreateWarehouse([FromBody] Warehouse warehouse) { return Ok(await _stockService.CreateWarehouseAsync(warehouse)); }

        [HttpGet("products")]
        public async Task<IActionResult> GetAllProducts() { return Ok(await _stockService.GetAllProductsAsync()); }

        [HttpPost("products")]
        public async Task<IActionResult> CreateProduct([FromBody] Product product) { return Ok(await _stockService.CreateProductAsync(product)); }

        [HttpGet("transfers")]
        public async Task<IActionResult> GetTransferHistory() { return Ok(await _stockService.GetTransferHistoryAsync()); }

        [HttpPost("transfers")]
        public async Task<IActionResult> TransferStock([FromBody] StockTransfer transfer)
        {
            try { return Ok(await _stockService.TransferStockAsync(transfer)); }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }
    }
}