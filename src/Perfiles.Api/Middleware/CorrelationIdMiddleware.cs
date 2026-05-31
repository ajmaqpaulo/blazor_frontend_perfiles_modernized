using Serilog.Context;

namespace Perfiles.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Request-Id";
    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var id = ctx.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id))
            id = Guid.NewGuid().ToString("N")[..16];

        ctx.Response.Headers[HeaderName] = id;
        using (LogContext.PushProperty("RequestId", id))
        {
            await _next(ctx);
        }
    }
}
