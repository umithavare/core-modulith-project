using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Middleware;

public sealed class RequestTimingMiddleware(
    RequestDelegate next,
    ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsed = stopwatch.ElapsedMilliseconds;

            if (elapsed > 500)
            {
                logger.LogWarning(
                    "Slow request: {Method} {Path} took {ElapsedMs}ms (Status: {StatusCode})",
                    context.Request.Method, context.Request.Path, elapsed, context.Response.StatusCode);
            }
            else
            {
                logger.LogDebug(
                    "{Method} {Path} completed in {ElapsedMs}ms (Status: {StatusCode})",
                    context.Request.Method, context.Request.Path, elapsed, context.Response.StatusCode);
            }
        }
    }
}
