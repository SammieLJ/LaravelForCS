using Microsoft.Extensions.Options;

namespace LaraSharp.Authentication;

/// <summary>Rejects missing or weak settings at start-up. Messages never contain the signing key.</summary>
internal sealed class JwtAuthenticationOptionsValidator : IValidateOptions<JwtAuthenticationOptions>
{
    private const int MinimumDistinctCharacters = 10;

    public ValidateOptionsResult Validate(string? name, JwtAuthenticationOptions options)
    {
        var failures = new List<string>();
        var section = JwtAuthenticationOptions.SectionName;

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add($"{section}:Audience is required.");
        }

        var hasAuthority = !string.IsNullOrWhiteSpace(options.Authority);
        var hasKey = !string.IsNullOrEmpty(options.SigningKey);

        if (hasAuthority == hasKey)
        {
            failures.Add($"Set exactly one of {section}:Authority and {section}:SigningKey.");
        }
        else if (hasAuthority)
        {
            ValidateAuthority(options, section, failures);
        }
        else
        {
            ValidateKey(options, section, failures);
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void ValidateAuthority(JwtAuthenticationOptions options, string section, List<string> failures)
    {
        if (!Uri.TryCreate(options.Authority, UriKind.Absolute, out var authority)
            || (authority.Scheme != Uri.UriSchemeHttps && authority.Scheme != Uri.UriSchemeHttp))
        {
            failures.Add($"{section}:Authority must be an absolute http or https address.");
        }
        else if (authority.Scheme == Uri.UriSchemeHttp && options.RequireHttpsMetadata)
        {
            failures.Add($"{section}:Authority must use https. Set {section}:RequireHttpsMetadata to false only for local development.");
        }
    }

    private static void ValidateKey(JwtAuthenticationOptions options, string section, List<string> failures)
    {
        var key = options.SigningKey!;

        if (key.Length < JwtAuthenticationOptions.MinimumSigningKeyLength
            || key.Distinct().Count() < MinimumDistinctCharacters)
        {
            failures.Add(
                $"{section}:SigningKey is too weak. Use at least {JwtAuthenticationOptions.MinimumSigningKeyLength} " +
                "random characters, for example from a secret store or an environment variable.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add($"{section}:Issuer is required when {section}:SigningKey is used.");
        }
    }
}
