namespace LaraSharp.Authentication;

/// <summary>
/// Settings for validating JWT bearer tokens, read from the <c>Authentication:Jwt</c> configuration section.
/// Provide either <see cref="Authority"/> (tokens from an identity provider) or <see cref="SigningKey"/> (a shared secret).
/// </summary>
public sealed class JwtAuthenticationOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "Authentication:Jwt";

    /// <summary>The smallest accepted <see cref="SigningKey"/> length in characters (256 bits for HS256).</summary>
    public const int MinimumSigningKeyLength = 32;

    /// <summary>
    /// The address of the identity provider. Signing keys and the issuer are discovered from it.
    /// Must be an https address unless <see cref="RequireHttpsMetadata"/> is turned off.
    /// </summary>
    public string? Authority { get; set; }

    /// <summary>
    /// A shared secret for HMAC-signed tokens, at least <see cref="MinimumSigningKeyLength"/> characters.
    /// Keep it in user secrets or an environment variable, never in a file in the repository.
    /// </summary>
    public string? SigningKey { get; set; }

    /// <summary>The audience tokens must be issued for. Required.</summary>
    public string? Audience { get; set; }

    /// <summary>The issuer tokens must carry. Required with <see cref="SigningKey"/>; optional with <see cref="Authority"/>.</summary>
    public string? Issuer { get; set; }

    /// <summary>Whether the identity provider metadata must be fetched over https. Default true.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;
}
