using Serilog.Context;

namespace RDC_API.Api.Middleware;

/// <summary>
/// Ensures every request has a <c>X-Correlation-Id</c> (header or generated), echoes it on the response,
/// and pushes <c>CorrelationId</c> into Serilog <see cref="LogContext"/> for Application Insights and console.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    public const string HttpContextItemKey = "CorrelationId";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
            correlationId = Guid.NewGuid().ToString("N");

        context.Response.Headers.Append(HeaderName, correlationId);
        context.Items[HttpContextItemKey] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }
}
