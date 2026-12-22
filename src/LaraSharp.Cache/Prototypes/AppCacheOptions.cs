namespace LaraSharp.Cache.Prototypes;

/// <summary>Prototype settings, read from the <c>Cache</c> configuration section. They may change.</summary>
public sealed class AppCacheOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "Cache";

    /// <summary>Added in front of every key and tag, so applications sharing a cache do not collide. Default empty.</summary>
    public string KeyPrefix { get; set; } = string.Empty;

    /// <summary>How long entries live when the call gives no duration. Default 300 seconds.</summary>
    public int DefaultDurationSeconds { get; set; } = 300;
}
