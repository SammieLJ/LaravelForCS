using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace LaraSharp.Authentication.Tests;

public sealed class JwtAuthenticationTests
{
    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["Authentication:Jwt:SigningKey"] = TestTokens.Key,
        ["Authentication:Jwt:Issuer"] = TestTokens.Issuer,
        ["Authentication:Jwt:Audience"] = TestTokens.Audience,
    };

    private static async Task<WebApplication> StartAsync(
        Dictionary<string, string?> settings,
        string environment = "Production")
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddLaraSharpAuthentication(builder.Configuration);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/me", (HttpContext context) => context.User.Identity?.Name).RequireAuthorization();
        app.MapGet("/open", () => "open").AllowAnonymous();

        await app.StartAsync();
        return app;
    }

    private static async Task<HttpResponseMessage> GetMeAsync(Dictionary<string, string?> settings, string? token)
    {
        await using var app = await StartAsync(settings);
        using var client = app.GetTestClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.GetAsync("/me");
    }

    [Fact]
    public async Task Valid_token_is_accepted_and_name_claim_is_the_identity_name()
    {
        using var response = await GetMeAsync(ValidSettings(), TestTokens.Create(subject: "alice"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("alice", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Missing_token_is_unauthorized()
    {
        using var response = await GetMeAsync(ValidSettings(), token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Open_route_does_not_need_a_token()
    {
        await using var app = await StartAsync(ValidSettings());
        using var client = app.GetTestClient();

        Assert.Equal("open", await client.GetStringAsync("/open"));
    }

    public static TheoryData<string, string> RejectedTokens() => new()
    {
        { "expired", TestTokens.Create(lifetime: TimeSpan.FromMinutes(-10)) },
        { "wrong audience", TestTokens.Create(audience: "someone-else") },
        { "wrong issuer", TestTokens.Create(issuer: "https://evil.test") },
        { "wrong key", TestTokens.Create(key: "another-key-for-tests-0123456789-ABCDEFG") },
        { "unsigned", TestTokens.Unsigned() },
        { "not a token", "not-a-jwt" },
    };

    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public async Task Bad_tokens_are_unauthorized(string reason, string token)
    {
        using var response = await GetMeAsync(ValidSettings(), token);

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, reason);
    }

    [Fact]
    public async Task Other_hmac_algorithms_are_accepted()
    {
        // HS512 needs a key of at least 512 bits (64 characters here).
        const string longKey = "a-longer-key-for-hs512-tests-0123456789-ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var settings = ValidSettings();
        settings["Authentication:Jwt:SigningKey"] = longKey;

        using var response = await GetMeAsync(
            settings,
            TestTokens.Create(key: longKey, algorithm: SecurityAlgorithms.HmacSha512));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public static TheoryData<string, Action<Dictionary<string, string?>>> InvalidSettings() => new()
    {
        { "Audience", s => s.Remove("Authentication:Jwt:Audience") },
        { "exactly one", s => s.Remove("Authentication:Jwt:SigningKey") },
        { "exactly one", s => s["Authentication:Jwt:Authority"] = "https://login.test" },
        { "too weak", s => s["Authentication:Jwt:SigningKey"] = "short" },
        { "too weak", s => s["Authentication:Jwt:SigningKey"] = new string('a', 64) },
        { "Issuer", s => s.Remove("Authentication:Jwt:Issuer") },
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public async Task Invalid_settings_stop_the_application_at_start_up(
        string expectedMention,
        Action<Dictionary<string, string?>> break_)
    {
        var settings = ValidSettings();
        break_(settings);

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(async () =>
        {
            await using var app = await StartAsync(settings);
        });

        Assert.Contains(expectedMention, exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(TestTokens.Key, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Weak_key_message_does_not_contain_the_key()
    {
        var settings = ValidSettings();
        settings["Authentication:Jwt:SigningKey"] = "my-secret-123";

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(async () =>
        {
            await using var app = await StartAsync(settings);
        });

        Assert.DoesNotContain("my-secret-123", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Authority_over_http_is_rejected_unless_explicitly_allowed()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Authentication:Jwt:Authority"] = "http://login.test",
            ["Authentication:Jwt:Audience"] = TestTokens.Audience,
        };

        await Assert.ThrowsAsync<OptionsValidationException>(async () =>
        {
            await using var app = await StartAsync(settings);
        });

        var validator = new JwtAuthenticationOptionsValidator();
        var options = new JwtAuthenticationOptions
        {
            Authority = settings["Authentication:Jwt:Authority"],
            Audience = TestTokens.Audience,
            RequireHttpsMetadata = false,
        };

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    // The reason a token was refused helps a developer, and an attacker. It is only sent in Development.
    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public async Task The_challenge_explains_the_failure_only_in_development(string environment, bool explains)
    {
        await using var app = await StartAsync(ValidSettings(), environment);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            TestTokens.Create(audience: "someone-else"));

        using var response = await client.GetAsync("/me");
        var challenge = response.Headers.WwwAuthenticate.ToString();
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.StartsWith("Bearer", challenge, StringComparison.Ordinal);
        Assert.Equal(explains, challenge.Contains("error_description", StringComparison.Ordinal));
        Assert.DoesNotContain("someone-else", body, StringComparison.Ordinal);
        Assert.DoesNotContain(TestTokens.Key, challenge + body, StringComparison.Ordinal);
        if (!explains)
        {
            Assert.DoesNotContain("someone-else", challenge, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            AuthenticationExtensions.AddLaraSharpAuthentication(null!, new ConfigurationBuilder().Build()));
        Assert.Throws<ArgumentNullException>(() =>
            new ServiceCollection().AddLaraSharpAuthentication(null!));
    }
}
