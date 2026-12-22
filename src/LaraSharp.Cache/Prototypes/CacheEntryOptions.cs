namespace LaraSharp.Cache.Prototypes;

/// <summary>Options for one cached entry.</summary>
public sealed class CacheEntryOptions
{
    /// <summary>How long the entry lives. Default: <see cref="AppCacheOptions.DefaultDurationSeconds"/>.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>Tags for invalidating several entries at once with <see cref="IAppCache.ForgetTagAsync"/>.</summary>
    public IReadOnlyCollection<string> Tags { get; init; } = [];
}
