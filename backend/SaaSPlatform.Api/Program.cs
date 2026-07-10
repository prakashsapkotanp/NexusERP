using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SaaSPlatform.Core.Interfaces;
using SaaSPlatform.Infrastructure.Data;
using SaaSPlatform.Infrastructure.Services;
using SaaSPlatform.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add standard Web API services
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

// DI for SaaS Platform Core/Infrastructure Services
builder.Services.AddScoped<ITenantProvider, TenantProvider>();
builder.Services.AddDbContext<TenantDbContext>();

builder.Services.AddScoped<IAccountingService, AccountingService>();
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddScoped<IProcurementService, ProcurementService>();
builder.Services.AddScoped<IBillingService, BillingService>();

// Register background hosted service for PO generation
builder.Services.AddHostedService<PurchaseOrderGenerator>();

// Enforce Policy-based Authorization matching module claims to endpoints
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ProcurementPolicy", policy => policy.RequireClaim("Permission", "Procurement", "Admin"));
    options.AddPolicy("BillingPolicy", policy => policy.RequireClaim("Permission", "Billing", "Admin"));
    options.AddPolicy("StockPolicy", policy => policy.RequireClaim("Permission", "Stock", "Admin"));
    options.AddPolicy("AccountingPolicy", policy => policy.RequireClaim("Permission", "Accounting", "Admin"));
});

// Configure CORS for Angular dashboard integration
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Enable CORS
app.UseCors();

// Add Mock Authentication middleware and standard authorization
app.UseMiddleware<MockAuthMiddleware>();
app.UseAuthorization();

// Map controllers
app.MapControllers();

app.Run();
