using Microsoft.AspNetCore.Authorization;

namespace LaraSharp.Authentication;

/// <summary>Authorization defaults.</summary>
public static class AuthorizationExtensions
{
    /// <summary>
    /// Makes every endpoint that has no authorization metadata require an authenticated user (the fallback policy).
    /// Open a route explicitly with <c>AllowAnonymous()</c>.
    /// </summary>
    public static AuthorizationOptions RequireAuthenticatedUserByDefault(this AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        return options;
    }
}
