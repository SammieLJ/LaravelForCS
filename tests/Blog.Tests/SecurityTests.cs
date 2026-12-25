using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Blog.Tests;

// Written by hand: these pin the behaviour the generated controllers rely on (docs/security.md, APP-01).
public sealed class SecurityTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;

    public SecurityTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False");
            builder.UseSetting("Database:EnsureCreated", "true");
            builder.UseSetting("Authentication:Jwt:Authority", "");
            builder.UseSetting("Authentication:Jwt:Issuer", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:Audience", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:SigningKey", TestToken.Key);
            builder.UseSetting("SecurityDefaults:RateLimit:Enabled", "false");
        });
    }

    private HttpClient SignedInClient() => TestToken.SignIn(_factory.CreateClient(), "posts");

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_database);
    }

    // The controller copies the declared fields only, so a client cannot choose the key.
    [Fact]
    public async Task Store_IgnoresFieldsTheRequestDoesNotDeclare()
    {
        using var client = SignedInClient();

        using var response = await client.PostAsJsonAsync("/posts", new { name = "Mine", id = 999 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(999, created.GetProperty("id").GetInt32());
        Assert.DoesNotContain("/999", response.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    // A list never returns an unbounded number of rows.
    [Fact]
    public async Task Index_ReturnsAtMost100Items()
    {
        using var client = SignedInClient();
        for (var index = 0; index < 101; index++)
        {
            using var created = await client.PostAsJsonAsync("/posts", new { name = $"Post {index}" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var items = await client.GetFromJsonAsync<JsonElement>("/posts");

        Assert.Equal(100, items.GetArrayLength());
    }

    // The {id:int} route constraint rejects anything else before a controller runs.
    [Theory]
    [InlineData("/posts/abc")]
    [InlineData("/posts/1;2")]
    [InlineData("/posts/99999999999")]
    [InlineData("/posts/-1")]
    public async Task Show_RejectsUnusableIdentifiers(string path)
    {
        using var client = SignedInClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Store_RejectsTooLongNames_WithoutEchoingTheValue()
    {
        using var client = SignedInClient();
        var name = new string('x', 121);

        using var response = await client.PostAsJsonAsync("/posts", new { name });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.DoesNotContain(name, body, StringComparison.Ordinal);
    }
}
