using Microsoft.EntityFrameworkCore;

namespace LaraSharp.Scheduler.Prototypes;

/// <summary>Records that a run was queued. Its key lets only one instance queue it.</summary>
internal sealed class ScheduledRun
{
    public required string Task { get; set; }

    /// <summary>Milliseconds since 1970 in UTC.</summary>
    public long DueAt { get; set; }
}

/// <summary>Adds the scheduler's table to an application's model.</summary>
public static class SchedulerModelExtensions
{
    /// <summary>
    /// Call it from <c>OnModelCreating</c>, next to <c>AddLaraSharpQueue()</c>. The table
    /// <c>larasharp_scheduled_runs</c> is then created by the application's migrations.
    /// </summary>
    public static ModelBuilder AddLaraSharpScheduler(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<ScheduledRun>(run =>
        {
            run.ToTable("larasharp_scheduled_runs");
            run.Property(row => row.Task).HasMaxLength(100);
            run.HasKey(row => new { row.Task, row.DueAt });
        });
        return modelBuilder;
    }
}
