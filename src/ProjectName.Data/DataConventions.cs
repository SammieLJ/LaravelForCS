using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ProjectName.Data;

/// <summary>Registers Entity Framework Core contexts using framework conventions.</summary>
public static class DataConventions
{
    /// <summary>
    /// Registers a scoped context that reads its connection string from configuration when first used.
    /// The application chooses the provider.
    /// </summary>
    /// <param name="services">The application's service collection.</param>
    /// <param name="useProvider">Applies a provider, for example <c>options.UseSqlite(connectionString)</c>.</param>
    /// <param name="connectionName">The name below <c>ConnectionStrings</c>.</param>
    public static IServiceCollection AddProjectNameData<TContext>(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder, string> useProvider,
        string connectionName = "Default")
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(useProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);

        services.AddDbContext<TContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(connectionName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException($"Connection string '{connectionName}' is not configured.");
            }

            useProvider(options, connectionString);
        });

        return services;
    }
}
