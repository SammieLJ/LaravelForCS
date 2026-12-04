using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ProjectName.Abstractions;

namespace ProjectName.Hosting;

/// <summary>Creates an ASP.NET Core application with ProjectName framework services registered.</summary>
public static class ProjectNameApplication
{
    /// <summary>Creates the application builder and registers the initial framework services.</summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <returns>A configured, but not yet started, ASP.NET Core application.</returns>
    public static WebApplication Create(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddProjectNameFramework();

        return builder.Build();
    }

    /// <summary>Adds the initial ProjectName framework services to a service collection.</summary>
    /// <param name="services">The application's service collection.</param>
    /// <returns>The same service collection for fluent composition.</returns>
    public static IServiceCollection AddProjectNameFramework(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IProjectNameService, ProjectNameServiceMarker>();
        return services;
    }

    private sealed class ProjectNameServiceMarker : IProjectNameService
    {
    }
}
