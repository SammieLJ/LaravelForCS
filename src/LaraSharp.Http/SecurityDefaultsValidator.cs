using Microsoft.Extensions.Options;

namespace LaraSharp.Http;

internal sealed class SecurityDefaultsValidator : IValidateOptions<SecurityDefaultsOptions>
{
    public ValidateOptionsResult Validate(string? name, SecurityDefaultsOptions options)
    {
        var failures = new List<string>();
        var section = SecurityDefaultsOptions.SectionName;

        if (options.Https.HstsMaxAgeDays < 1)
        {
            failures.Add($"{section}:Https:HstsMaxAgeDays must be at least 1.");
        }

        if (options.Https.Port is < 1 or > 65535)
        {
            failures.Add($"{section}:Https:Port must be between 1 and 65535.");
        }

        if (options.RateLimit.PermitLimit < 1)
        {
            failures.Add($"{section}:RateLimit:PermitLimit must be at least 1.");
        }

        if (options.RateLimit.WindowSeconds < 1)
        {
            failures.Add($"{section}:RateLimit:WindowSeconds must be at least 1.");
        }

        if (options.Body.MaxBytes < 1)
        {
            failures.Add($"{section}:Body:MaxBytes must be at least 1.");
        }

        foreach (var origin in options.Cors.AllowedOrigins)
        {
            if (!IsOrigin(origin))
            {
                failures.Add(
                    $"{section}:Cors:AllowedOrigins contains an invalid origin. List each origin as scheme and host, " +
                    "for example https://app.example.com. Wildcards are not allowed.");
                break;
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsOrigin(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.PathAndQuery == "/"
        && !value.Contains('*', StringComparison.Ordinal)
        && !value.EndsWith('/');
}
