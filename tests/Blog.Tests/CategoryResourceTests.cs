using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Blog.Tests;

public sealed class CategoryResourceTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;

    public CategoryResourceTests(WebApplicationFactory<Program> factory)
    {
        // Every test gets its own SQLite database.
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False");
            builder.UseSetting("Database:EnsureCreated", "true");

            // Placeholder settings so the application starts. The tests sign in with the scheme below instead.
            builder.UseSetting("Authentication:Jwt:Authority", "");
            builder.UseSetting("Authentication:Jwt:Issuer", "tests");
            builder.UseSetting("Authentication:Jwt:Audience", "tests");
            builder.UseSetting("Authentication:Jwt:SigningKey", $"{Guid.NewGuid():N}{Guid.NewGuid():N}");
            builder.ConfigureTestServices(services => services
                .AddAuthentication(TestUser.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestUser>(TestUser.SchemeName, configureOptions: null));
        });
    }

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_database);
    }

    [Fact]
    public async Task Resource_CanBeCreatedUpdatedAndDeleted()
    {
        using var client = _factory.CreateClient();

        using var created = await client.PostAsJsonAsync("/categories", new { name = "First" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location;
        Assert.NotNull(location);

        using var updated = await client.PutAsJsonAsync(location, new { name = "Second" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Contains("Second", await client.GetStringAsync(location));

        using var deleted = await client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var missing = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Store_RejectsInvalidInput()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/categories", new { name = "" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("\"name\"", await response.Content.ReadAsStringAsync());
    }

    // Signs every request in as one test user who has the permission for this resource.
    private sealed class TestUser(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity(
                [new Claim("sub", "test-user"), new Claim("permission", "categories")],
                SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
