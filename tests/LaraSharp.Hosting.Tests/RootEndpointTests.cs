using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LaraSharp.Hosting.Tests;

public sealed class RootEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RootEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetRoot_ReturnsFrameworkGreeting()
    {
        using var response = await _client.GetAsync("/");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Hello from LaraSharp!", await response.Content.ReadAsStringAsync());
    }
}
