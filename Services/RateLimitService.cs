using Microsoft.Extensions.Caching.Memory;

namespace StudyAbroad.Services;

/// <summary>
/// Simple in-memory rate limiter to protect login/register/forgot-password endpoints
/// from brute-force and automated scanning (e.g. Nuclei, HTTPX, Katana).
/// </summary>
public class RateLimitService
{
    private readonly IMemoryCache _cache;

    public RateLimitService(IMemoryCache cache) => _cache = cache;

    /// <summary>
    /// Returns true if the request is allowed, false if the limit is exceeded.
    /// </summary>
    public bool IsAllowed(string key, int maxRequests, int windowSeconds)
    {
        var count = _cache.Get<int>(key);
        if (count >= maxRequests)
            return false;

        _cache.Set(key, count + 1, TimeSpan.FromSeconds(windowSeconds));
        return true;
    }

    /// <summary>
    /// Resets the counter for a key (e.g. after successful login).
    /// </summary>
    public void Reset(string key) => _cache.Remove(key);
}
