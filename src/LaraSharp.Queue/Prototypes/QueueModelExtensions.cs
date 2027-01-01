using Microsoft.EntityFrameworkCore;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Adds the queue's table to an application's model.</summary>
public static class QueueModelExtensions
{
    /// <summary>
    /// Call it from <c>OnModelCreating</c>. The table <c>larasharp_jobs</c> is then created by the application's
    /// migrations.
    /// </summary>
    public static ModelBuilder AddLaraSharpQueue(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<QueuedJob>(job =>
        {
            job.ToTable("larasharp_jobs");
            job.Property(row => row.Name).HasMaxLength(100);
            job.Property(row => row.ErrorType).HasMaxLength(200);
            job.Property(row => row.ErrorMessage).HasMaxLength(2000);
            job.HasIndex(row => new { row.FailedAt, row.AvailableAt });
        });
        return modelBuilder;
    }
}
