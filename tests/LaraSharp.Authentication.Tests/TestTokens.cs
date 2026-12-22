using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LaraSharp.Authentication.Tests;

/// <summary>Issues tokens for tests. It lives in the test project on purpose: the framework never issues tokens.</summary>
internal static class TestTokens
{
    public const string Key = "k3y-for-tests-0123456789-abcdefghij-XYZ";
    public const string Issuer = "https://issuer.test";
    public const string Audience = "blog-api";

    public static string Create(
        string key = Key,
        string issuer = Issuer,
        string audience = Audience,
        TimeSpan? lifetime = null,
        string algorithm = SecurityAlgorithms.HmacSha256,
        string subject = "alice",
        IReadOnlyDictionary<string, object>? claims = null)
    {
        var now = DateTime.UtcNow;
        var expires = now + (lifetime ?? TimeSpan.FromMinutes(10));
        var allClaims = new Dictionary<string, object> { ["name"] = subject, ["sub"] = subject };
        foreach (var (type, value) in claims ?? new Dictionary<string, object>())
        {
            allClaims[type] = value;
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = now.AddMinutes(-30),
            IssuedAt = now.AddMinutes(-30),
            Expires = expires,
            Claims = allClaims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                algorithm),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    /// <summary>A token with <c>"alg":"none"</c> and no signature.</summary>
    public static string Unsigned()
    {
        static string Encode(string json) => Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(json));
        var exp = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();
        var header = Encode("""{"alg":"none","typ":"JWT"}""");
        var payload = Encode($$"""{"iss":"{{Issuer}}","aud":"{{Audience}}","exp":{{exp}},"name":"mallory"}""");
        return $"{header}.{payload}.";
    }
}
