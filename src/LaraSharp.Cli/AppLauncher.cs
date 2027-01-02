using System.Collections.Concurrent;
using System.Diagnostics;

namespace LaraSharp.Cli;

/// <summary>The result of running an application for the tool.</summary>
/// <param name="ExitCode">The exit code, or <see langword="null"/> when the application had to be stopped after the timeout.</param>
/// <param name="Output">The last lines the application wrote.</param>
internal sealed record AppRun(int? ExitCode, string Output);

/// <summary>Starts an application so that it writes what the tool asks for to a file.</summary>
internal interface IAppLauncher
{
    /// <param name="project">The project directory or project file.</param>
    /// <param name="build">Whether to build the project first.</param>
    /// <param name="variables">Environment variables that tell the application what to write, and where.</param>
    /// <param name="timeout">How long to wait before stopping the application.</param>
    AppRun Run(string project, bool build, IReadOnlyDictionary<string, string> variables, TimeSpan timeout);
}

/// <summary>Runs the application with <c>dotnet run</c>.</summary>
internal sealed class DotnetRunLauncher : IAppLauncher
{
    private const int OutputLines = 20;

    /// <summary>The setting the framework reads; see <c>LaraSharp.Hosting</c>.</summary>
    internal const string DumpVariable = "LaraSharp__RouteListFile";

    public AppRun Run(string project, bool build, IReadOnlyDictionary<string, string> variables, TimeSpan timeout)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Directory.Exists(project)
                ? project
                : Path.GetDirectoryName(Path.GetFullPath(project))!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add("--project");
        start.ArgumentList.Add(Path.GetFullPath(project));
        start.ArgumentList.Add("--no-launch-profile");
        if (!build)
        {
            start.ArgumentList.Add("--no-build");
        }

        foreach (var (name, value) in variables)
        {
            start.Environment[name] = value;
        }

        // Port 0 lets the system pick a free port, so a running copy of the application does not conflict.
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment["DOTNET_NOLOGO"] = "1";

        var lines = new ConcurrentQueue<string>();
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) => Remember(lines, e.Data);
        process.ErrorDataReceived += (_, e) => Remember(lines, e.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            return new AppRun(null, Tail(lines));
        }

        // Waits for the asynchronous output readers to finish.
        process.WaitForExit();
        return new AppRun(process.ExitCode, Tail(lines));
    }

    private static void Remember(ConcurrentQueue<string> lines, string? line)
    {
        if (line is null)
        {
            return;
        }

        lines.Enqueue(line);
        while (lines.Count > OutputLines)
        {
            lines.TryDequeue(out _);
        }
    }

    private static string Tail(ConcurrentQueue<string> lines) => string.Join(Environment.NewLine, lines);
}
