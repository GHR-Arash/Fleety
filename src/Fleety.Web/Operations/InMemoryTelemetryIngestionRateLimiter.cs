using System.Security.Cryptography;
using System.Text;

namespace Fleety.Web.Operations;

public sealed class InMemoryTelemetryIngestionRateLimiter(TelemetryIngestionRateLimitOptions options)
{
    private readonly object syncRoot = new();
    private readonly Dictionary<string, RateLimitWindow> windows = new(StringComparer.Ordinal);

    /// <summary>
    /// Attempts to consume one telemetry ingestion permit for the request partition.
    /// </summary>
    public RateLimitLease TryAcquire(HttpContext httpContext)
    {
        if (!options.Enabled)
        {
            return RateLimitLease.Allowed;
        }

        var now = DateTimeOffset.UtcNow;
        var window = TimeSpan.FromSeconds(options.WindowSeconds);
        var key = BuildPartitionKey(httpContext);

        lock (syncRoot)
        {
            PruneExpired(now, window);

            if (!windows.TryGetValue(key, out var current)
                || now - current.StartedAt >= window)
            {
                windows[key] = new RateLimitWindow(now, Count: 1);
                return RateLimitLease.Allowed;
            }

            if (current.Count >= options.PermitLimit)
            {
                var retryAfter = current.StartedAt + window - now;
                return RateLimitLease.Rejected(Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)));
            }

            windows[key] = current with { Count = current.Count + 1 };
            return RateLimitLease.Allowed;
        }
    }

    private static string BuildPartitionKey(HttpContext httpContext)
    {
        var authorization = httpContext.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authorization))
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(authorization));
            return $"auth:{Convert.ToHexString(hash)}";
        }

        return $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    }

    private void PruneExpired(DateTimeOffset now, TimeSpan window)
    {
        var expiredKeys = windows
            .Where(pair => now - pair.Value.StartedAt >= window)
            .Select(pair => pair.Key)
            .ToArray();

        foreach (var key in expiredKeys)
        {
            windows.Remove(key);
        }
    }

    private sealed record RateLimitWindow(DateTimeOffset StartedAt, int Count);
}

public sealed record RateLimitLease(bool IsAllowed, int? RetryAfterSeconds)
{
    public static RateLimitLease Allowed { get; } = new(IsAllowed: true, RetryAfterSeconds: null);

    public static RateLimitLease Rejected(int retryAfterSeconds) =>
        new(IsAllowed: false, retryAfterSeconds);
}
