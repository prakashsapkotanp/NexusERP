using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SaaSPlatform.Api.Middleware
{
    public class MockAuthMiddleware
    {
        private readonly RequestDelegate _next;
        public MockAuthMiddleware(RequestDelegate next) { _next = next; }

        public async Task InvokeAsync(HttpContext context)
        {
            var claims = new List<Claim>();
            if (context.Request.Headers.TryGetValue("X-User-Role", out var roles))
            {
                foreach (var role in roles.ToString().Split(','))
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
                    claims.Add(new Claim("Permission", role.Trim()));
                }
            }
            if (context.Request.Headers.TryGetValue("X-User-Permissions", out var permissions))
            {
                foreach (var permission in permissions.ToString().Split(','))
                {
                    claims.Add(new Claim("Permission", permission.Trim()));
                }
            }
            if (claims.Count > 0)
            {
                var identity = new ClaimsIdentity(claims, "MockAuthScheme");
                context.User = new ClaimsPrincipal(identity);
            }
            else
            {
                if (!context.Request.Headers.ContainsKey("X-Mock-Guest"))
                {
                    var identity = new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.Role, "Admin"),
                        new Claim("Permission", "Admin"),
                        new Claim("Permission", "Billing"),
                        new Claim("Permission", "Procurement"),
                        new Claim("Permission", "Stock"),
                        new Claim("Permission", "Accounting")
                    }, "MockAuthScheme");
                    context.User = new ClaimsPrincipal(identity);
                }
            }
            await _next(context);
        }
    }
}