using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ProjectName.Hosting.Tests;

public sealed class RouteListTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"routes-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        if (File.Exists(_file))
        {
            File.Delete(_file);
        }
    }

    [Fact]
    public void WritesTheMappedRoutes_WhenTheSettingNamesAFile()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("ProjectName:RouteListFile", _file));

        // Creating the client starts the host, which runs the hook.
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(File.ReadAllText(_file));
        var routes = document.RootElement.EnumerateArray().ToArray();

        Assert.Contains(routes, route =>
            route.GetProperty("pattern").GetString() == "/" && route.GetProperty("methods").GetString() == "GET");
        Assert.Contains(routes, route =>
            route.GetProperty("pattern").GetString() == "/posts" && route.GetProperty("methods").GetString() == "POST");
    }

    [Fact]
    public void WritesNothing_WhenTheSettingIsMissing()
    {
        using var factory = new WebApplicationFactory<Program>();

        using var client = factory.CreateClient();

        Assert.False(File.Exists(_file));
    }
}
