using System.Globalization;
using System.Text.Json;

namespace LaraSharp.Cli;

/// <summary>Lists the jobs an application's queue has given up on.</summary>
public sealed class QueueFailedCommand : ICommand
{
    private readonly IAppLauncher _launcher;

    /// <summary>Creates the command.</summary>
    public QueueFailedCommand()
        : this(new DotnetRunLauncher())
    {
    }

    internal QueueFailedCommand(IAppLauncher launcher) => _launcher = launcher;

    /// <inheritdoc />
    public string Name => "queue:failed";

    /// <inheritdoc />
    public string Description => "Lists failed jobs. Runs the application's startup code.";

    /// <inheritdoc />
    public string Usage =>
        "queue:failed --project <dir|file> [--environment <name>] [--json] [--no-build] [--timeout <seconds>]";

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (QueueArguments.Parse(arguments, allowJson: true) is not { Values.Count: 0 } options)
        {
            error.WriteLine($"Usage: {Usage}");
            return 1;
        }

        if (QueueRun.Ask(_launcher, options, "failed", error) is not { } result)
        {
            return 1;
        }

        if (options.Json)
        {
            output.WriteLine(JsonSerializer.Serialize(result.Jobs, QueueRun.JsonOptions));
        }
        else if (result.Jobs.Count == 0)
        {
            output.WriteLine("No failed jobs.");
        }
        else
        {
            output.Write(Format(result.Jobs));
        }

        if (result.Total > result.Jobs.Count)
        {
            error.WriteLine($"Only the newest {result.Jobs.Count} of {result.Total} failed jobs are listed.");
        }

        return 0;
    }

    internal static string Format(IReadOnlyList<FailedJobInfo> jobs)
    {
        string[] header = ["ID", "JOB", "ATTEMPTS", "FAILED (UTC)", "ERROR"];
        var rows = jobs
            .Select(job => new[]
            {
                job.Id.ToString(CultureInfo.InvariantCulture),
                Printable(job.Name, 100),
                job.Attempts.ToString(CultureInfo.InvariantCulture),
                job.FailedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                Printable($"{job.ErrorType?.Split('.')[^1]}: {job.ErrorMessage}", 100),
            })
            .Prepend(header)
            .ToArray();

        var widths = Enumerable.Range(0, header.Length)
            .Select(column => rows.Max(row => row[column].Length))
            .ToArray();

        var lines = rows.Select(row => string.Join(
            "  ",
            row.Select((cell, column) => column == row.Length - 1 ? cell : cell.PadRight(widths[column]))));

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    // Error messages can hold text from outside; it must not move the cursor or recolor the terminal.
    private static string Printable(string text, int length)
    {
        var clean = string.Concat(text.Select(character =>
            char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.Format
                ? ' '
                : character));
        return clean.Length <= length ? clean : clean[..(length - 3)] + "...";
    }
}

/// <summary>Puts failed jobs back in the queue.</summary>
public sealed class QueueRetryCommand : ICommand
{
    private readonly IAppLauncher _launcher;

    /// <summary>Creates the command.</summary>
    public QueueRetryCommand()
        : this(new DotnetRunLauncher())
    {
    }

    internal QueueRetryCommand(IAppLauncher launcher) => _launcher = launcher;

    /// <inheritdoc />
    public string Name => "queue:retry";

    /// <inheritdoc />
    public string Description => "Puts failed jobs back in the queue. Runs the application's startup code.";

    /// <inheritdoc />
    public string Usage =>
        "queue:retry <id|all> --project <dir|file> [--environment <name>] [--no-build] [--timeout <seconds>]";

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (QueueArguments.Parse(arguments, allowJson: false) is not { Values: [var which] } options
            || !(which == "all" || (long.TryParse(which, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                && id > 0)))
        {
            error.WriteLine($"Usage: {Usage}");
            return 1;
        }

        if (QueueRun.Ask(_launcher, options, $"retry:{which}", error) is not { } result)
        {
            return 1;
        }

        output.WriteLine($"Failed jobs put back in the queue: {result.Retried}.");
        return 0;
    }
}

/// <summary>A failed job as written by the framework.</summary>
internal sealed record FailedJobInfo(
    long Id,
    string Name,
    int Attempts,
    DateTimeOffset FailedAt,
    string? ErrorType,
    string? ErrorMessage);

internal sealed record QueueResult(string? Error, int Retried, int Total, IReadOnlyList<FailedJobInfo> Jobs);

internal sealed record QueueArguments(
    string Project,
    string? EnvironmentName,
    bool Json,
    bool Build,
    int TimeoutSeconds,
    IReadOnlyList<string> Values)
{
    private const int DefaultTimeoutSeconds = 60;

    /// <summary>Returns null when the arguments are not understood.</summary>
    public static QueueArguments? Parse(IReadOnlyList<string> arguments, bool allowJson)
    {
        string? project = null;
        string? environment = null;
        var json = false;
        var build = true;
        var timeout = DefaultTimeoutSeconds;
        var values = new List<string>();

        for (var index = 0; index < arguments.Count; index++)
        {
            switch (arguments[index])
            {
                case "--json" when allowJson:
                    json = true;
                    break;
                case "--no-build":
                    build = false;
                    break;
                case "--project" when index + 1 < arguments.Count && project is null:
                    project = arguments[++index];
                    break;
                case "--environment" when index + 1 < arguments.Count && environment is null:
                    environment = arguments[++index];
                    break;
                case "--timeout" when index + 1 < arguments.Count
                    && int.TryParse(arguments[index + 1], out timeout)
                    && timeout > 0:
                    index++;
                    break;
                case var value when !value.StartsWith('-'):
                    values.Add(value);
                    break;
                default:
                    return null;
            }
        }

        return project is null ? null : new QueueArguments(project, environment, json, build, timeout, values);
    }
}

/// <summary>Runs the application with a queue command and reads what it wrote.</summary>
internal static class QueueRun
{
    internal const string CommandVariable = "LaraSharp__QueueCommand";

    internal const string ResultFileVariable = "LaraSharp__QueueCommandFile";

    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Returns null after explaining the problem on <paramref name="error"/>.</summary>
    public static QueueResult? Ask(IAppLauncher launcher, QueueArguments options, string command, TextWriter error)
    {
        if (!Directory.Exists(options.Project) && !File.Exists(options.Project))
        {
            error.WriteLine("--project must name an existing directory or project file.");
            return null;
        }

        var file = Path.Combine(Path.GetTempPath(), $"larasharp-queue-{Guid.NewGuid():N}.json");
        var variables = new Dictionary<string, string>
        {
            [CommandVariable] = command,
            [ResultFileVariable] = file,
        };
        if (options.EnvironmentName is { } name)
        {
            variables["ASPNETCORE_ENVIRONMENT"] = name;
            variables["DOTNET_ENVIRONMENT"] = name;
        }

        try
        {
            var run = launcher.Run(
                options.Project, options.Build, variables, TimeSpan.FromSeconds(options.TimeoutSeconds));

            // The result is written before the application starts listening, so it counts even if that fails.
            if (!File.Exists(file))
            {
                error.WriteLine(run.ExitCode is null
                    ? $"The application did not answer within {options.TimeoutSeconds} seconds and was stopped."
                    : $"The application exited with code {run.ExitCode} without answering. "
                        + "It must call AddLaraSharpQueue<TContext>.");
                if (run.Output.Length > 0)
                {
                    error.WriteLine();
                    error.WriteLine("Last output of the application:");
                    error.WriteLine(run.Output);
                }

                return null;
            }

            QueueResult? result;
            try
            {
                result = JsonSerializer.Deserialize<QueueResult>(File.ReadAllText(file), JsonOptions);
            }
            catch (JsonException exception)
            {
                error.WriteLine($"The application's answer could not be read: {exception.Message}");
                return null;
            }

            if (result?.Error is { } message)
            {
                error.WriteLine(message);
                return null;
            }

            return result;
        }
        finally
        {
            File.Delete(file);
        }
    }
}
