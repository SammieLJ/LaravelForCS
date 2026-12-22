using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace LaraSharp.Cache.Prototypes;

internal sealed class HybridAppCache(HybridCache cache, IOptions<AppCacheOptions> options) : IAppCache
{
    internal const int MaxKeyLength = 512;
    private const int MaxTagLength = 128;

    public ValueTask<T> RememberAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? entryOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var fullKey = FullKey(key);

        var duration = entryOptions?.Duration ?? TimeSpan.FromSeconds(options.Value.DefaultDurationSeconds);
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(entryOptions), "The duration must be positive.");
        }

        var tags = entryOptions?.Tags.Select(FullTag).ToArray();
        var hybridOptions = new HybridCacheEntryOptions { Expiration = duration, LocalCacheExpiration = duration };

        return cache.GetOrCreateAsync(
            fullKey,
            factory,
            static (factory, token) => factory(token),
            hybridOptions,
            tags,
            cancellationToken);
    }

    public ValueTask ForgetAsync(string key, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(FullKey(key), cancellationToken);

    public ValueTask ForgetTagAsync(string tag, CancellationToken cancellationToken = default) =>
        cache.RemoveByTagAsync(FullTag(tag), cancellationToken);

    private string FullKey(string key)
    {
        Validate(key, MaxKeyLength, nameof(key));
        return options.Value.KeyPrefix + key;
    }

    // Tags get the prefix too, so an application cannot invalidate another application's entries,
    // and a tag can never be the reserved wildcard.
    private string FullTag(string tag)
    {
        Validate(tag, MaxTagLength, nameof(tag));
        if (tag.Contains('*', StringComparison.Ordinal) || tag.Contains(',', StringComparison.Ordinal))
        {
            throw new ArgumentException("A tag must not contain '*' or ','.", nameof(tag));
        }

        return options.Value.KeyPrefix + tag;
    }

    private static void Validate(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        if (value.Length > maxLength)
        {
            throw new ArgumentException($"The value is longer than {maxLength} characters.", name);
        }

        if (value.Any(char.IsControl))
        {
            throw new ArgumentException("The value must not contain control characters.", name);
        }
    }
}
