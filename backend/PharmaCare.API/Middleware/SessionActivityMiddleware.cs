using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Middleware;

/// <summary>
/// Enforces the SRS US-01 / NFR 30-minute inactivity session expiration for authenticated requests.
/// </summary>
public class SessionActivityMiddleware
{
    private readonly RequestDelegate _next;

    public SessionActivityMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ISessionTracker sessionTracker)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var jti = context.User.FindFirstValue(JwtRegisteredClaimNames.Jti);
            if (string.IsNullOrWhiteSpace(jti) || !sessionTracker.ValidateAndTouch(jti))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    status = 401,
                    message = "Session expired due to 30 minutes of inactivity. Please sign in again."
                }));
                return;
            }
        }

        await _next(context);
    }
}
