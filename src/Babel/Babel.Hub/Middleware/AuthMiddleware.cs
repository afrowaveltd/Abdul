using System.Security.Claims;
using System.Text;
using Babel.Hub.Services;

namespace Babel.Hub.Middleware;

public class AuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILdapAuthService _ldapAuthService;
    private readonly IHostEnvironment _env;

    public AuthMiddleware(RequestDelegate next, ILdapAuthService ldapAuthService, IHostEnvironment env)
    {
        _next = next;
        _ldapAuthService = ldapAuthService;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;

        if (path?.Contains("/hubs/monitor", StringComparison.OrdinalIgnoreCase) == true)
        {
            await _next(context);
            return;
        }

        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            var (username, password) = ExtractCredentials(authHeader);

            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
            {
                var result = await _ldapAuthService.AuthenticateAsync(username, password);

                if (result.Success)
                {
                    var groups = await _ldapAuthService.GetUserGroupsAsync(username);
                    var claims = new List<Claim> { new(ClaimTypes.Name, username) };
                    claims.AddRange(groups.Select(g => new Claim("Group", g)));
                    var isAdmin = groups.Contains("nas_admins", StringComparer.OrdinalIgnoreCase) ||
                                  groups.Contains("Domain Admins", StringComparer.OrdinalIgnoreCase);
                    claims.Add(new Claim("IsAdmin", isAdmin.ToString()));

                    var identity = new ClaimsIdentity(claims, "LdapAuth");
                    context.User = new ClaimsPrincipal(identity);
                    await _next(context);
                    return;
                }
            }

            context.Response.StatusCode = 401;
            context.Response.Headers.WWWAuthenticate = "Basic realm=\"Babel Hub\"";
            return;
        }

        if (_env.IsDevelopment())
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, "anonymous"),
                new("IsAdmin", "true"),
            };

            var identity = new ClaimsIdentity(claims, "AnonymousAuth");
            context.User = new ClaimsPrincipal(identity);
        }
        else
        {
            context.Response.StatusCode = 401;
            context.Response.Headers.WWWAuthenticate = "Basic realm=\"Babel Hub\"";
            return;
        }

        await _next(context);
    }

    private static (string username, string password) ExtractCredentials(string authHeader)
    {
        try
        {
            var encoded = authHeader["Basic ".Length..].Trim();
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
            var separatorIndex = decoded.IndexOf(':');
            if (separatorIndex < 0) return (decoded, "");
            return (decoded[..separatorIndex], decoded[(separatorIndex + 1)..]);
        }
        catch
        {
            return ("", "");
        }
    }
}