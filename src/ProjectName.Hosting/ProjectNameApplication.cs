using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectName.Abstractions;

namespace ProjectName.Hosting;

/// <summary>Creates an ASP.NET Core application with ProjectName framework services registered.</summary>
public static class ProjectNameApplication
{
    /// <summary>Creates an application builder with the framework services registered.</summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <returns>A standard builder that accepts further services and configuration.</returns>
    public static WebApplicationBuilder CreateBuilder(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddProjectNameFramework();

        return builder;
    }

    /// <summary>Creates and builds an application.</summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <param name="configure">Optional callback that runs before the application is built.</param>
    /// <returns>A configured, but not yet started, ASP.NET Core application.</returns>
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = CreateBuilder(args);
        configure?.Invoke(builder);

        return builder.Build();
    }

    /// <summary>Adds the initial ProjectName framework services to a service collection.</summary>
    /// <param name="services">The application's service collection.</param>
    /// <returns>The same service collection for fluent composition.</returns>
    public static IServiceCollection AddProjectNameFramework(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IProjectNameService, ProjectNameServiceMarker>();
        services.AddHostedService<RouteListHostedService>();
        return services;
    }

    private sealed class ProjectNameServiceMarker : IProjectNameService
    {
    }
}
