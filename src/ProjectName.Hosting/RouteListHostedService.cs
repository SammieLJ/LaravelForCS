using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ProjectName.Hosting;

/// <summary>
/// Writes the mapped routes to a file and stops the application, when the
/// <c>ProjectName:RouteListFile</c> setting names a file. Does nothing otherwise.
/// </summary>
/// <remarks>
/// The command-line tool uses this to implement <c>route:list</c>. Set it with the environment variable
/// <c>ProjectName__RouteListFile</c>. The application starts normally, so its startup code runs.
/// </remarks>
internal sealed class RouteListHostedService(
    IConfiguration configuration,
    IServiceProvider services,
    IHostApplicationLifetime lifetime,
    ILogger<RouteListHostedService> logger) : IHostedService
{
    internal const string SettingName = "ProjectName:RouteListFile";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var path = configuration[SettingName];
        if (!string.IsNullOrEmpty(path))
        {
            // Routes are mapped after the host is built, so wait until the application has started.
            lifetime.ApplicationStarted.Register(() => Dump(path));
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void Dump(string path)
    {
        try
        {
            var routes = services.GetServices<EndpointDataSource>()
                .SelectMany(source => source.Endpoints)
                .OfType<RouteEndpoint>()
                .Select(endpoint => new RouteEntry(
                    endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { HttpMethods.Count: > 0 } metadata
                        ? string.Join(',', metadata.HttpMethods)
                        : "*",
                    endpoint.RoutePattern.RawText ?? string.Empty,
                    endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName,
                    endpoint.DisplayName))
                .OrderBy(route => route.Pattern, StringComparer.Ordinal)
                .ThenBy(route => route.Methods, StringComparer.Ordinal)
                .ToArray();

            File.WriteAllText(path, JsonSerializer.Serialize(routes, JsonOptions));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            logger.LogError(exception, "Could not write the route list to '{Path}'.", path);
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    private sealed record RouteEntry(string Methods, string Pattern, string? Name, string? Handler);
}
