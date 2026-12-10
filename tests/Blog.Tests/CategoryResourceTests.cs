using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
}
