using Cronos;

namespace LaraSharp.Scheduler.Prototypes;

/// <summary>The jobs to queue and when. Filled in by <c>AddSchedule</c>.</summary>
public sealed class Schedule
{
    internal List<ScheduledJob> Jobs { get; } = [];

    /// <summary>Adds a task that queues <paramref name="job"/>. Say when with <see cref="ScheduledJob.Cron"/>.</summary>
    /// <param name="name">
    /// A name of at most 100 characters, used once. Instances of the application agree on a run by this name, so
    /// keep it the same between versions.
    /// </param>
    /// <param name="job">A job registered with <c>AddJob</c>. The same data is queued every time.</param>
    public ScheduledJob Job(string name, object job)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, 100, nameof(name));
        ArgumentNullException.ThrowIfNull(job);
        var task = new ScheduledJob(name, job);
        Jobs.Add(task);
        return task;
    }
}

/// <summary>One task of the schedule.</summary>
public sealed class ScheduledJob
{
    internal ScheduledJob(string name, object job)
    {
        Name = name;
        Data = job;
    }

    internal string Name { get; }

    internal object Data { get; }

    internal CronExpression? Expression { get; private set; }

    internal TimeZoneInfo Zone { get; private set; } = TimeZoneInfo.Utc;

    /// <summary>
    /// Runs at the times of a five-field cron expression: minute, hour, day of month, month, day of week.
    /// </summary>
    /// <param name="expression">For example <c>0 3 * * *</c> for every day at 03:00.</param>
    /// <param name="timeZone">
    /// The zone the expression is read in; UTC by default. A time skipped when clocks go forward runs right after
    /// the gap; a fixed time that happens twice when they go back runs once.
    /// </param>
    /// <exception cref="FormatException">The expression is not valid.</exception>
    /// <exception cref="ArgumentException">The expression never occurs.</exception>
    public void Cron(string expression, TimeZoneInfo? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var parsed = CronExpression.Parse(expression);
        var zone = timeZone ?? TimeZoneInfo.Utc;
        if (parsed.GetNextOccurrence(DateTimeOffset.UnixEpoch, zone) is null)
        {
            throw new ArgumentException("The cron expression never occurs.", nameof(expression));
        }

        Expression = parsed;
        Zone = zone;
    }

    internal DateTimeOffset? NextAfter(DateTimeOffset time) => Expression!.GetNextOccurrence(time, Zone);
}
