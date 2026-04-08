using System.Text.Json;
using BaseProject.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Middleware;

/// <summary>
/// Middleware that intercepts mutating HTTP requests (POST, PUT, PATCH) with an
/// Idempotency-Key header, caches the response, and returns the cached response
/// on duplicate requests — preventing duplicate side effects from network retries.
///
/// Usage: Clients send "Idempotency-Key: {guid}" header on POST/PUT/PATCH.
/// </summary>
public sealed class IdempotencyMiddleware(
    ICacheService cacheService,
    ILogger<IdempotencyMiddleware> logger) : IMiddleware
{
    private const string IdempotencyHeader = "Idempotency-Key";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private static readonly HashSet<string> MutatingMethods =
        ["POST", "PUT", "PATCH"];

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!MutatingMethods.Contains(context.Request.Method))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(IdempotencyHeader, out var idempotencyKey)
            || string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await next(context);
            return;
        }

        var cacheKey = $"idempotency:{idempotencyKey}";

        var cached = await cacheService.GetAsync<IdempotencyEntry>(cacheKey);
        if (cached is not null)
        {
            logger.LogInformation(
                "Idempotency cache hit for key {Key}, returning cached {StatusCode} response",
                idempotencyKey, cached.StatusCode);

            context.Response.StatusCode = cached.StatusCode;
            context.Response.ContentType = cached.ContentType ?? "application/json";

            foreach (var header in cached.Headers)
                context.Response.Headers[header.Key] = header.Value;

            if (cached.Body is not null)
                await context.Response.Body.WriteAsync(cached.Body);

            return;
        }

        var originalBodyStream = context.Response.Body;
        using var memoryStream = new MemoryStream();
        context.Response.Body = memoryStream;

        await next(context);

        memoryStream.Seek(0, SeekOrigin.Begin);
        var responseBody = memoryStream.ToArray();

        // Only cache successful responses (2xx)
        if (context.Response.StatusCode is >= 200 and < 300)
        {
            var entry = new IdempotencyEntry
            {
                StatusCode = context.Response.StatusCode,
                ContentType = context.Response.ContentType,
                Body = responseBody,
                Headers = context.Response.Headers
                    .Where(h => !h.Key.StartsWith("Transfer-", StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(h => h.Key, h => h.Value.ToString())
            };

            await cacheService.SetAsync(cacheKey, entry, CacheDuration);

            logger.LogDebug("Cached idempotent response for key {Key}", idempotencyKey.ToString());
        }

        memoryStream.Seek(0, SeekOrigin.Begin);
        await memoryStream.CopyToAsync(originalBodyStream);
        context.Response.Body = originalBodyStream;
    }

    private sealed class IdempotencyEntry
    {
        public int StatusCode { get; init; }
        public string? ContentType { get; init; }
        public byte[]? Body { get; init; }
        public Dictionary<string, string> Headers { get; init; } = [];
    }
}
