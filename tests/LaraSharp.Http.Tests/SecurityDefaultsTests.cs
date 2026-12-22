using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace LaraSharp.Http.Tests;

public sealed class SecurityDefaultsTests
{
    private static async Task<WebApplication> StartAsync(
        Dictionary<string, string?>? settings = null,
        string environment = "Production")
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings ?? []);
        builder.Services.AddLaraSharpHttp();
        builder.Services.AddLaraSharpSecurityDefaults(builder.Configuration);

        var app = builder.Build();
        app.UseLaraSharpHttp();
        app.UseLaraSharpSecurityDefaults();
        app.MapGet("/", () => "ok");
        app.MapPost("/echo", () => "received");

        await app.StartAsync();
        return app;
    }

    private static HttpClient Client(WebApplication app, string baseAddress = "https://example.test")
    {
        var client = app.GetTestClient();
        client.BaseAddress = new Uri(baseAddress);
        return client;
    }

    [Fact]
    public async Task Basic_headers_are_added_to_every_response_including_errors()
    {
        await using var app = await StartAsync();
        using var client = Client(app);

        foreach (var path in new[] { "/", "/missing" })
        {
            using var response = await client.GetAsync(path);

            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        }
    }

    [Fact]
    public async Task Headers_can_be_switched_off()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:Headers:Enabled"] = "false" });
        using var client = Client(app);

        using var response = await client.GetAsync("/");

        Assert.False(response.Headers.Contains("X-Content-Type-Options"));
    }

    [Fact]
    public async Task Hsts_is_sent_over_https_outside_development()
    {
        await using var app = await StartAsync();
        using var client = Client(app);

        using var response = await client.GetAsync("/");

        Assert.Equal("max-age=31536000", response.Headers.GetValues("Strict-Transport-Security").Single());
    }

    [Fact]
    public async Task No_hsts_and_no_redirect_in_development()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:Https:Port"] = "443" }, "Development");

        using (var https = Client(app))
        {
            using var response = await https.GetAsync("/");
            Assert.False(response.Headers.Contains("Strict-Transport-Security"));
        }

        using var http = Client(app, "http://example.test");
        using var plain = await http.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, plain.StatusCode);
    }

    [Fact]
    public async Task Http_is_redirected_to_https_outside_development()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:Https:Port"] = "443" });
        using var client = Client(app, "http://example.test");

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.StartsWith("https://example.test", response.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Requests_over_the_limit_get_429_problem_details_with_retry_after()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:RateLimit:PermitLimit"] = "3" });
        using var client = Client(app);

        for (var i = 0; i < 3; i++)
        {
            using var allowed = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Rate_limit_can_be_switched_off()
    {
        await using var app = await StartAsync(new()
        {
            ["SecurityDefaults:RateLimit:PermitLimit"] = "1",
            ["SecurityDefaults:RateLimit:Enabled"] = "false",
        });
        using var client = Client(app);

        for (var i = 0; i < 5; i++)
        {
            using var response = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Oversized_bodies_get_413_problem_details()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:Body:MaxBytes"] = "100" });
        using var client = Client(app);

        using var big = await client.PostAsync("/echo", new StringContent(new string('x', 101), Encoding.UTF8));
        using var small = await client.PostAsync("/echo", new StringContent(new string('x', 100), Encoding.UTF8));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, big.StatusCode);
        Assert.Equal("application/problem+json", big.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, small.StatusCode);
    }

    [Fact]
    public async Task Cors_is_off_unless_origins_are_listed()
    {
        await using var app = await StartAsync();
        using var client = Client(app);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Origin", "https://app.example.com");

        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Cors_allows_only_the_listed_origins()
    {
        await using var app = await StartAsync(new() { ["SecurityDefaults:Cors:AllowedOrigins:0"] = "https://app.example.com" });
        using var client = Client(app);

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/");
        allowed.Headers.Add("Origin", "https://app.example.com");
        using var allowedResponse = await client.SendAsync(allowed);

        using var other = new HttpRequestMessage(HttpMethod.Get, "/");
        other.Headers.Add("Origin", "https://evil.example.com");
        using var otherResponse = await client.SendAsync(other);

        Assert.Equal("https://app.example.com", allowedResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(allowedResponse.Headers.Contains("Access-Control-Allow-Credentials"));
        Assert.False(otherResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("SecurityDefaults:RateLimit:PermitLimit", "0")]
    [InlineData("SecurityDefaults:RateLimit:WindowSeconds", "0")]
    [InlineData("SecurityDefaults:Body:MaxBytes", "0")]
    [InlineData("SecurityDefaults:Https:HstsMaxAgeDays", "0")]
    [InlineData("SecurityDefaults:Https:Port", "70000")]
    [InlineData("SecurityDefaults:Cors:AllowedOrigins:0", "*")]
    [InlineData("SecurityDefaults:Cors:AllowedOrigins:0", "https://app.example.com/path")]
    [InlineData("SecurityDefaults:Cors:AllowedOrigins:0", "https://app.example.com/")]
    [InlineData("SecurityDefaults:Cors:AllowedOrigins:0", "not-an-origin")]
    public async Task Invalid_settings_stop_the_application_at_start_up(string key, string value)
    {
        await Assert.ThrowsAsync<OptionsValidationException>(async () =>
        {
            await using var app = await StartAsync(new() { [key] = value });
        });
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            SecurityDefaults.AddLaraSharpSecurityDefaults(null!, new ConfigurationBuilder().Build()));
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddLaraSharpSecurityDefaults(null!));
        Assert.Throws<ArgumentNullException>(() => SecurityDefaults.UseLaraSharpSecurityDefaults(null!));
    }
}
