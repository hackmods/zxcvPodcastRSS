using FeedForge.Application.Auth;

namespace FeedForge.Api.Auth;

public sealed class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _requireApiKey;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _requireApiKey = configuration.GetValue("Auth:RequireApiKey", false);
    }

    public async Task InvokeAsync(HttpContext context, ApiKeyService apiKeys)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (IsAnonymousPath(path))
        {
            await _next(context);
            return;
        }

        var auth = context.Request.Headers.Authorization.ToString();
        var key = await apiKeys.ValidateAsync(auth, context.RequestAborted);
        if (key is not null)
        {
            context.Items["ApiKey"] = key;
            await _next(context);
            return;
        }

        if (!_requireApiKey)
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "Valid API key required. Use Authorization: Bearer ff_live_..." });
    }

    private static bool IsAnonymousPath(string path)
    {
        if (path is "/" or "/health" or "/swagger" || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (path.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/media/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/hangfire", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Public/unlisted feed documents use token query auth, not API keys.
        if (path.Contains("/rss.xml", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/feed.json", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/chapters.json", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/chapters.vtt", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // tus creation/upload can be authenticated optionally; allow for large uploads UX
        if (path.StartsWith("/files", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/uploads/tus", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }
}
