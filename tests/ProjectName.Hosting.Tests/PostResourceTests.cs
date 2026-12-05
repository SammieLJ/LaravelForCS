using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ProjectName.Hosting.Tests;

public sealed class PostResourceTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Resource_CanBeCreatedUpdatedAndDeleted()
    {
        using var client = factory.CreateClient();

        using var created = await client.PostAsJsonAsync("/posts", new { name = "First" });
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
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/posts", new { name = "" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("\"name\"", await response.Content.ReadAsStringAsync());
    }
}
