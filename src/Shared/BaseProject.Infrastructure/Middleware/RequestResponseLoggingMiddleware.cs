using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace BaseProject.Infrastructure.Middleware;

/// <summary>
/// Logs HTTP request and response details for every API call.
/// Captures: method, path, query, status code, duration, request/response body sizes.
/// Sensitive headers (Authorization) are masked.
/// </summary>
public sealed class RequestResponseLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestResponseLoggingMiddleware> logger)
{
    private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Cookie", "Set-Cookie", "X-API-Key"
    };

    private const int MaxBodyLogSize = 4096;

    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldSkip(context.Request.Path))
        {
            await next(context);
            return;
        }

        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "N/A";
        var stopwatch = Stopwatch.StartNew();

        // Log Request
        var requestBody = await ReadRequestBodyAsync(context.Request);
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            logger.LogInformation(
                "HTTP {Method} {Path}{Query} | Body: {RequestBodySize} bytes | From: {RemoteIp}",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString,
                requestBody?.Length ?? 0,
                context.Connection.RemoteIpAddress);

            if (!string.IsNullOrEmpty(requestBody))
            {
                logger.LogDebug("Request Body: {RequestBody}", Truncate(requestBody));
            }
        }

        // Capture Response
        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();

            responseBody.Seek(0, SeekOrigin.Begin);
            var responseText = await new StreamReader(responseBody).ReadToEndAsync();
            responseBody.Seek(0, SeekOrigin.Begin);

            await responseBody.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                var level = context.Response.StatusCode >= 500 ? LogLevel.Error
                    : context.Response.StatusCode >= 400 ? LogLevel.Warning
                    : LogLevel.Information;

                logger.Log(level,
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms | Body: {ResponseBodySize} bytes",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    responseText.Length);

                if (context.Response.StatusCode >= 400 && !string.IsNullOrEmpty(responseText))
                {
                    logger.LogDebug("Response Body: {ResponseBody}", Truncate(responseText));
                }
            }
        }
    }

    private static async Task<string?> ReadRequestBodyAsync(HttpRequest request)
    {
        if (!request.ContentLength.HasValue || request.ContentLength == 0)
            return null;

        request.EnableBuffering();
        request.Body.Position = 0;

        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();

        request.Body.Position = 0;
        return body;
    }

    private static string Truncate(string value)
    {
        return value.Length <= MaxBodyLogSize
            ? value
            : string.Concat(value.AsSpan(0, MaxBodyLogSize), "... [TRUNCATED]");
    }

    private static bool ShouldSkip(PathString path)
    {
        return path.StartsWithSegments("/health")
            || path.StartsWithSegments("/swagger");
    }
}
