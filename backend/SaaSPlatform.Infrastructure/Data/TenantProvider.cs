using Microsoft.AspNetCore.Http;
using SaaSPlatform.Core.Interfaces;

namespace SaaSPlatform.Infrastructure.Data
{
    public class TenantProvider : ITenantProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private string? _overrideTenantId;

        public TenantProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string GetTenantId()
        {
            if (!string.IsNullOrEmpty(_overrideTenantId)) return _overrideTenantId;
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                if (httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader)) return tenantHeader.ToString();
                if (httpContext.Request.Query.TryGetValue("tenant", out var tenantQuery)) return tenantQuery.ToString();
                var host = httpContext.Request.Host.Host;
                if (!string.IsNullOrEmpty(host) && host != "localhost" && host != "127.0.0.1")
                {
                    var parts = host.Split('.');
                    if (parts.Length > 1) return parts[0];
                }
            }
            return "default";
        }

        public void SetTenantId(string tenantId)
        {
            _overrideTenantId = tenantId;
        }
    }
}