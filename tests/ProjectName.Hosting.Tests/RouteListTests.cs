using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ProjectName.Hosting.Tests;

public sealed class RouteListTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"routes-{Guid.NewGuid():N}.json");
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"routes-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        foreach (var path in new[] { _file, _database })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void WritesTheMappedRoutes_WhenTheSettingNamesAFile()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ProjectName:RouteListFile", _file);
                builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False");
            });

        // Creating the client starts the host, which runs the hook. The hook then stops the application on purpose,
        // so the factory can find its host already disposed. The file is written before that happens.
        try
        {
            using var client = factory.CreateClient();
        }
        catch (ObjectDisposedException)
        {
        }

        using var document = JsonDocument.Parse(File.ReadAllText(_file));
        var routes = document.RootElement.EnumerateArray().ToArray();

        Assert.Contains(routes, route =>
            route.GetProperty("pattern").GetString() == "/" && route.GetProperty("methods").GetString() == "GET");
        Assert.Contains(routes, route =>
            route.GetProperty("pattern").GetString() == "/posts/" && route.GetProperty("methods").GetString() == "POST");
    }

    [Fact]
    public void WritesNothing_WhenTheSettingIsMissing()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False"));

        using var client = factory.CreateClient();

        Assert.False(File.Exists(_file));
    }
}
