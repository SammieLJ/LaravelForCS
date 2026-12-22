namespace LaraSharp.Cache.Prototypes;

/// <summary>
/// Prototype of a small cache API over <c>HybridCache</c>. Its shape may change.
/// </summary>
/// <remarks>
/// <para>
/// <b>Rule:</b> never cache a value that depends on the caller (the signed-in user, a tenant, a role) with a key that
/// does not contain the caller. Build such keys with <see cref="CacheKey.ForUser"/>. Anything else is shared by everyone.
/// </para>
/// <para>Cached values are not trusted input: do not cache raw request data and then act on it as if it were validated.</para>
/// </remarks>
public interface IAppCache
{
    /// <summary>
    /// Returns the cached value for <paramref name="key"/>, or runs <paramref name="factory"/> once (concurrent callers
    /// wait for it) and caches the result.
    /// </summary>
    ValueTask<T> RememberAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Removes one entry.</summary>
    ValueTask ForgetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Removes every entry that was cached with the tag.</summary>
    ValueTask ForgetTagAsync(string tag, CancellationToken cancellationToken = default);
}
