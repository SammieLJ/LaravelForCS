namespace LaraSharp.Http;

/// <summary>
/// Settings for <see cref="SecurityDefaults.AddLaraSharpSecurityDefaults"/>, read from the <c>SecurityDefaults</c>
/// configuration section. Every part has a switch and a conservative default.
/// </summary>
public sealed class SecurityDefaultsOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "SecurityDefaults";

    /// <summary>HTTPS redirection and HSTS. They are only applied outside the Development environment.</summary>
    public HttpsOptions Https { get; set; } = new();

    /// <summary>Basic response headers.</summary>
    public HeadersOptions Headers { get; set; } = new();

    /// <summary>Request rate limit per client address.</summary>
    public RateLimitOptions RateLimit { get; set; } = new();

    /// <summary>Request body size limit.</summary>
    public BodyOptions Body { get; set; } = new();

    /// <summary>Cross-origin requests. Nothing is allowed unless origins are listed.</summary>
    public CorsOptions Cors { get; set; } = new();

    /// <summary>HTTPS redirection and HSTS settings.</summary>
    public sealed class HttpsOptions
    {
        /// <summary>Turns redirection and HSTS on or off. Default true.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>The HTTPS port to redirect to. Default: discovered by ASP.NET Core.</summary>
        public int? Port { get; set; }

        /// <summary>How long browsers remember to use HTTPS, in days. Default 365.</summary>
        public int HstsMaxAgeDays { get; set; } = 365;
    }

    /// <summary>Response header settings.</summary>
    public sealed class HeadersOptions
    {
        /// <summary>
        /// Adds <c>X-Content-Type-Options: nosniff</c>, <c>X-Frame-Options: DENY</c> and
        /// <c>Referrer-Policy: no-referrer</c> unless the response sets them. Default true.
        /// </summary>
        public bool Enabled { get; set; } = true;
    }

    /// <summary>Rate limit settings.</summary>
    public sealed class RateLimitOptions
    {
        /// <summary>Turns the limit on or off. Default true.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Requests allowed per window and client address. Default 100.</summary>
        public int PermitLimit { get; set; } = 100;

        /// <summary>The window length in seconds. Default 60.</summary>
        public int WindowSeconds { get; set; } = 60;
    }

    /// <summary>Body size settings.</summary>
    public sealed class BodyOptions
    {
        /// <summary>Turns the limit on or off. Default true.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>The largest accepted request body in bytes. Default 1 MiB.</summary>
        public long MaxBytes { get; set; } = 1_048_576;
    }

    /// <summary>CORS settings.</summary>
    public sealed class CorsOptions
    {
        /// <summary>
        /// Origins allowed to call the API from a browser, for example <c>https://app.example.com</c>. Empty (the
        /// default) means no CORS policy at all. Wildcards are rejected. Credentials are never allowed.
        /// </summary>
        public string[] AllowedOrigins { get; set; } = [];
    }
}
