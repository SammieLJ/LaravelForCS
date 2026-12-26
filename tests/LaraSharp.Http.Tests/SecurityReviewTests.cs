using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace LaraSharp.Http.Tests;

// Findings of the second security review (docs/security.md, APP-09).
public sealed class SecurityReviewTests
{
    private const string Origin = "https://app.example.com";

    private sealed record Payload(string? Name);

    private static async Task<WebApplication> StartAsync(
        Dictionary<string, string?> settings,
        string environment = "Production",
        bool kestrel = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        if (kestrel)
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");
        }
        else
        {
            builder.WebHost.UseTestServer();
        }

        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddLaraSharpHttp();
        builder.Services.AddLaraSharpSecurityDefaults(builder.Configuration);

        var app = builder.Build();
        app.UseLaraSharpHttp();
        app.UseLaraSharpSecurityDefaults();
        app.MapGet("/", () => "ok");
        app.MapGet("/boom", string () => throw new InvalidOperationException("internal detail"));
        app.MapPost("/payload", (Payload payload) => Results.Ok());

        await app.StartAsync();
        return app;
    }

    [Fact]
    public async Task Security_headers_survive_an_unhandled_exception()
    {
        await using var app = await StartAsync([]);
        using var client = app.GetTestClient();

        using var response = await client.GetAsync("/boom");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.DoesNotContain("internal detail", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    // Without CORS headers a browser cannot tell a rate limit or size error from a network failure.
    [Fact]
    public async Task Rejected_requests_from_an_allowed_origin_keep_cors_headers()
    {
        await using var app = await StartAsync(new()
        {
            ["SecurityDefaults:Cors:AllowedOrigins:0"] = Origin,
            ["SecurityDefaults:RateLimit:PermitLimit"] = "1",
            ["SecurityDefaults:Body:MaxBytes"] = "10",
            ["SecurityDefaults:Https:Enabled"] = "false",
        });
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Origin", Origin);

        using var allowed = await client.GetAsync("/");
        using var limited = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(Origin, limited.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Oversized_requests_count_against_the_rate_limit()
    {
        await using var app = await StartAsync(new()
        {
            ["SecurityDefaults:RateLimit:PermitLimit"] = "1",
            ["SecurityDefaults:Body:MaxBytes"] = "10",
        });
        using var client = app.GetTestClient();

        using var first = await client.PostAsync("/payload", new StringContent(new string('x', 50)));
        using var second = await client.PostAsync("/payload", new StringContent(new string('x', 50)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    // A chunked body has no Content-Length, so only the server can stop it. This needs the real server.
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task A_chunked_body_over_the_limit_is_refused(string environment)
    {
        await using var app = await StartAsync(
            new() { ["SecurityDefaults:Body:MaxBytes"] = "100", ["SecurityDefaults:Https:Enabled"] = "false" },
            environment,
            kestrel: true);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/payload")
        {
            Content = new StringContent($$"""{"name":"{{new string('x', 500)}}"}""", Encoding.UTF8, "application/json"),
        };
        request.Headers.TransferEncodingChunked = true;

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }
}
