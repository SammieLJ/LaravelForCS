using Microsoft.EntityFrameworkCore;

namespace ProjectName.Data;

/// <summary>A context that applies every entity configuration found in its own assembly.</summary>
public abstract class ConventionDbContext(DbContextOptions options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }
}
