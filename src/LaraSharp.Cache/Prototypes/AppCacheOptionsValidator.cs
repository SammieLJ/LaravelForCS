using Microsoft.Extensions.Options;

namespace LaraSharp.Cache.Prototypes;

internal sealed class AppCacheOptionsValidator : IValidateOptions<AppCacheOptions>
{
    public ValidateOptionsResult Validate(string? name, AppCacheOptions options)
    {
        var failures = new List<string>();

        if (options.DefaultDurationSeconds < 1)
        {
            failures.Add($"{AppCacheOptions.SectionName}:DefaultDurationSeconds must be at least 1.");
        }

        if (options.KeyPrefix.Length > 64 || options.KeyPrefix.Any(char.IsControl))
        {
            failures.Add($"{AppCacheOptions.SectionName}:KeyPrefix must be at most 64 characters without control characters.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
