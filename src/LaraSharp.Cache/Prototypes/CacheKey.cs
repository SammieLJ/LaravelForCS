using System.Security.Claims;
using System.Text;

namespace LaraSharp.Cache.Prototypes;

/// <summary>Builds cache keys that cannot collide by accident.</summary>
public static class CacheKey
{
    /// <summary>Joins the parts with <c>:</c>. A <c>:</c> or <c>\</c> inside a part is escaped, so different parts never produce the same key.</summary>
    public static string Create(params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (parts.Length == 0)
        {
            throw new ArgumentException("At least one part is required.", nameof(parts));
        }

        var builder = new StringBuilder();
        foreach (var part in parts)
        {
            ArgumentException.ThrowIfNullOrEmpty(part);
            if (builder.Length > 0)
            {
                builder.Append(':');
            }

            builder.Append(part.Replace("\\", "\\\\", StringComparison.Ordinal).Replace(":", "\\:", StringComparison.Ordinal));
        }

        return builder.ToString();
    }

    /// <summary>
    /// A key for a value that depends on the caller: <c>user:{id}:{parts}</c>, or <c>anonymous:{parts}</c> when nobody
    /// is signed in. The id is the <c>sub</c> claim, or the name identifier claim.
    /// </summary>
    /// <exception cref="InvalidOperationException">The user is signed in but has no id claim, so the key would be shared.</exception>
    public static string ForUser(ClaimsPrincipal user, params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(user);

        string owner;
        if (user.Identity?.IsAuthenticated == true)
        {
            var id = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException(
                    "The signed-in user has no 'sub' or name identifier claim, so a per-user cache key cannot be built.");
            }

            owner = Create("user", id);
        }
        else
        {
            owner = "anonymous";
        }

        return owner + ":" + Create(parts);
    }
}
