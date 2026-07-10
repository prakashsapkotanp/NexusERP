using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Infrastructure.Data;

namespace SaaSPlatform.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TenantsController : ControllerBase
    {
        private readonly TenantDbContext _dbContext;
        public TenantsController(TenantDbContext dbContext) { _dbContext = dbContext; }

        [HttpGet("current")]
        public async Task<IActionResult> GetCurrentTenant()
        {
            await _dbContext.Database.EnsureCreatedAsync();
            var tenant = await _dbContext.Tenants.FirstOrDefaultAsync();
            if (tenant == null)
            {
                tenant = new Tenant
                {
                    Id = "default",
                    Name = "Kathmandu Bookstore Enterprise",
                    Domain = "bookstore.saas.com",
                    CalendarSystem = "BS",
                    FiscalYearStartMonth = "Mid-July",
                    Region = "Bagmati"
                };
                _dbContext.Tenants.Add(tenant);
                await _dbContext.SaveChangesAsync();
            }
            return Ok(tenant);
        }

        [HttpPost]
        public async Task<IActionResult> SaveTenant([FromBody] Tenant tenantDto)
        {
            await _dbContext.Database.EnsureCreatedAsync();
            var tenant = await _dbContext.Tenants.FirstOrDefaultAsync();
            if (tenant == null)
            {
                tenant = new Tenant { Id = tenantDto.Id };
                _dbContext.Tenants.Add(tenant);
            }
            tenant.Name = tenantDto.Name;
            tenant.Domain = tenantDto.Domain;
            tenant.CalendarSystem = tenantDto.CalendarSystem;
            tenant.FiscalYearStartMonth = tenantDto.FiscalYearStartMonth;
            tenant.Region = tenantDto.Region;
            await _dbContext.SaveChangesAsync();
            return Ok(tenant);
        }
    }
}