using System.Security.Claims;

namespace Babel.Hub.Middleware;

public class AuthMiddleware
{
    private readonly RequestDelegate _next;

    public AuthMiddleware(RequestDelegate next)
    {
        _next = next;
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

        if (!string.IsNullOrEmpty(authHeader))
        {
            var userName = ExtractUserName(authHeader);

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, userName),
                new("IsAdmin", "true"),
            };

            var identity = new ClaimsIdentity(claims, "DomainAuth");
            context.User = new ClaimsPrincipal(identity);
        }
        else
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, "anonymous"),
                new("IsAdmin", "true"),
            };

            var identity = new ClaimsIdentity(claims, "AnonymousAuth");
            context.User = new ClaimsPrincipal(identity);
        }

        await _next(context);
    }

    private static string ExtractUserName(string authHeader)
    {
        if (authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var encoded = authHeader["Basic ".Length..].Trim();
                var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
                var separatorIndex = decoded.IndexOf('\\');
                if (separatorIndex >= 0)
                    return decoded[(separatorIndex + 1)..];
                separatorIndex = decoded.IndexOf(':');
                return separatorIndex >= 0 ? decoded[..separatorIndex] : decoded;
            }
            catch
            {
                return "unknown";
            }
        }

        return authHeader;
    }
}