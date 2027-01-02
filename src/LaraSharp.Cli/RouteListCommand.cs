using System.Text.Json;

namespace LaraSharp.Cli;

/// <summary>Lists the routes of an application by running it.</summary>
/// <remarks>
/// The application is started with <c>dotnet run</c>, so its startup code runs, including anything it
/// does before <c>app.Run()</c>. The framework writes the mapped routes to a file and stops the application.
/// </remarks>
public sealed class RouteListCommand : ICommand
{
    private const int DefaultTimeoutSeconds = 60;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly IAppLauncher _launcher;

    /// <summary>Creates the command.</summary>
    public RouteListCommand()
        : this(new DotnetRunLauncher())
    {
    }

    internal RouteListCommand(IAppLauncher launcher) => _launcher = launcher;

    /// <inheritdoc />
    public string Name => "route:list";

    /// <inheritdoc />
    public string Description => "Lists the routes of an application. Runs the application's startup code.";

    /// <inheritdoc />
    public string Usage => "route:list --project <dir|file> [--json] [--no-build] [--timeout <seconds>]";

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        string? project = null;
        var json = false;
        var build = true;
        var timeoutSeconds = DefaultTimeoutSeconds;

        for (var index = 0; index < arguments.Count; index++)
        {
            switch (arguments[index])
            {
                case "--json":
                    json = true;
                    break;
                case "--no-build":
                    build = false;
                    break;
                case "--project" when index + 1 < arguments.Count && project is null:
                    project = arguments[++index];
                    break;
                case "--timeout" when index + 1 < arguments.Count
                    && int.TryParse(arguments[index + 1], out timeoutSeconds)
                    && timeoutSeconds > 0:
                    index++;
                    break;
                default:
                    error.WriteLine($"Usage: {Usage}");
                    return 1;
            }
        }

        if (project is null)
        {
            error.WriteLine($"Usage: {Usage}");
            return 1;
        }

        if (!Directory.Exists(project) && !File.Exists(project))
        {
            error.WriteLine("--project must name an existing directory or project file.");
            return 1;
        }

        var dumpFile = Path.Combine(Path.GetTempPath(), $"larasharp-routes-{Guid.NewGuid():N}.json");
        try
        {
            var run = _launcher.Run(
                project,
                build,
                new Dictionary<string, string> { [DotnetRunLauncher.DumpVariable] = dumpFile },
                TimeSpan.FromSeconds(timeoutSeconds));

            if (run.ExitCode is null)
            {
                error.WriteLine($"The application did not list its routes within {timeoutSeconds} seconds and was stopped.");
                WriteOutput(error, run.Output);
                return 1;
            }

            if (!File.Exists(dumpFile))
            {
                error.WriteLine(
                    $"The application exited with code {run.ExitCode} without listing its routes. "
                    + "It must be created with LaraSharpApplication.CreateBuilder from LaraSharp.Hosting.");
                WriteOutput(error, run.Output);
                return 1;
            }

            RouteInfo[] routes;
            try
            {
                routes = JsonSerializer.Deserialize<RouteInfo[]>(File.ReadAllText(dumpFile), JsonOptions) ?? [];
            }
            catch (JsonException exception)
            {
                error.WriteLine($"The route list could not be read: {exception.Message}");
                return 1;
            }

            output.Write(json ? JsonSerializer.Serialize(routes, JsonOptions) + Environment.NewLine : Format(routes));
            return 0;
        }
        finally
        {
            File.Delete(dumpFile);
        }
    }

    internal static string Format(IReadOnlyList<RouteInfo> routes)
    {
        string[] header = ["METHODS", "PATTERN", "NAME", "HANDLER"];
        var rows = routes
            .Select(route => new[] { route.Methods, route.Pattern, route.Name ?? "-", route.Handler ?? "-" })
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

    private static void WriteOutput(TextWriter error, string output)
    {
        if (output.Length > 0)
        {
            error.WriteLine();
            error.WriteLine("Last output of the application:");
            error.WriteLine(output);
        }
    }
}

/// <summary>A route as written by the framework.</summary>
internal sealed record RouteInfo(string Methods, string Pattern, string? Name, string? Handler);
