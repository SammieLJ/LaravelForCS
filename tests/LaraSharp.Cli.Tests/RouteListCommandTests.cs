using Xunit;

namespace LaraSharp.Cli.Tests;

public sealed class RouteListCommandTests : IDisposable
{
    private const string Routes = """
        [
          { "methods": "GET", "pattern": "/", "name": null, "handler": "HTTP: GET /" },
          { "methods": "GET,HEAD", "pattern": "/posts/{id}", "name": "posts.show", "handler": null }
        ]
        """;

    private readonly string _project = Directory.CreateTempSubdirectory("routes-").FullName;

    public void Dispose() => Directory.Delete(_project, recursive: true);

    [Fact]
    public void PrintsATable()
    {
        var launcher = new FakeLauncher((_, file) => File.WriteAllText(file, Routes), exitCode: 0);

        var (exitCode, output, error) = Run(launcher, "--project", _project);

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        var lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("METHODS ", lines[0], StringComparison.Ordinal);
        Assert.Contains("PATTERN", lines[0], StringComparison.Ordinal);
        Assert.Contains("posts.show", lines[2], StringComparison.Ordinal);
        Assert.Contains("/posts/{id}", lines[2], StringComparison.Ordinal);
        Assert.Contains("HTTP: GET /", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void PrintsJson()
    {
        var launcher = new FakeLauncher((_, file) => File.WriteAllText(file, Routes), exitCode: 0);

        var (exitCode, output, _) = Run(launcher, "--project", _project, "--json");

        Assert.Equal(0, exitCode);
        Assert.Contains("\"pattern\": \"/posts/{id}\"", output, StringComparison.Ordinal);
        Assert.Contains("\"name\": \"posts.show\"", output, StringComparison.Ordinal);
    }

    [Fact]
    public void PassesTheOptionsToTheLauncher()
    {
        var launcher = new FakeLauncher((_, file) => File.WriteAllText(file, "[]"), exitCode: 0);

        Run(launcher, "--project", _project, "--no-build", "--timeout", "5");

        Assert.False(launcher.Build);
        Assert.Equal(TimeSpan.FromSeconds(5), launcher.Timeout);
        Assert.Equal(_project, launcher.Project);
    }

    [Fact]
    public void DeletesTheTemporaryFile()
    {
        var launcher = new FakeLauncher((_, file) => File.WriteAllText(file, "[]"), exitCode: 0);

        Run(launcher, "--project", _project);

        Assert.False(File.Exists(launcher.DumpFile));
    }

    [Fact]
    public void ReportsATimeout()
    {
        var launcher = new FakeLauncher((_, _) => { }, exitCode: null, output: "still starting");

        var (exitCode, output, error) = Run(launcher, "--project", _project, "--timeout", "3");

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("within 3 seconds", error, StringComparison.Ordinal);
        Assert.Contains("still starting", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportsAnApplicationThatExitsWithoutRoutes()
    {
        var launcher = new FakeLauncher((_, _) => { }, exitCode: 134, output: "Unhandled exception: boom");

        var (exitCode, _, error) = Run(launcher, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("exited with code 134", error, StringComparison.Ordinal);
        Assert.Contains("LaraSharpApplication.CreateBuilder", error, StringComparison.Ordinal);
        Assert.Contains("Unhandled exception: boom", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportsAnUnreadableRouteList()
    {
        var launcher = new FakeLauncher((_, file) => File.WriteAllText(file, "not json"), exitCode: 0);

        var (exitCode, _, error) = Run(launcher, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("could not be read", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("--json")]
    [InlineData("--project")]
    [InlineData("--timeout 0 --project x")]
    [InlineData("--timeout abc --project x")]
    [InlineData("--unknown")]
    public void RejectsBadArgumentsWithUsage(string commandLine)
    {
        var launcher = new FakeLauncher((_, _) => { }, exitCode: 0);
        var arguments = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var (exitCode, _, error) = Run(launcher, arguments);

        Assert.Equal(1, exitCode);
        Assert.False(launcher.WasRun);
        Assert.Contains("route:list --project", error, StringComparison.Ordinal);
    }

    [Fact]
    public void RequiresAnExistingProject()
    {
        var launcher = new FakeLauncher((_, _) => { }, exitCode: 0);

        var (exitCode, _, error) = Run(launcher, "--project", Path.Combine(_project, "missing"));

        Assert.Equal(1, exitCode);
        Assert.False(launcher.WasRun);
        Assert.Contains("--project must name an existing", error, StringComparison.Ordinal);
    }

    // Runs the real application: builds and starts the sample, so it takes a while.
    [Fact]
    public void ListsTheRoutesOfTheSample()
    {
        var sample = Path.Combine(RepositoryRoot(), "samples", "LaraSharp.Web");
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = new RouteListCommand().Run(
            ["--project", sample, "--timeout", "240"], output, error);

        if (exitCode != 0)
        {
            Assert.Fail(error.ToString());
        }

        Assert.Contains("/posts", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("POST", output.ToString(), StringComparison.Ordinal);
    }

    private static (int ExitCode, string Output, string Error) Run(FakeLauncher launcher, params string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = new RouteListCommand(launcher).Run(arguments, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LaraSharp.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private sealed class FakeLauncher(Action<string, string> action, int? exitCode, string output = "") : IAppLauncher
    {
        public bool WasRun { get; private set; }

        public string? Project { get; private set; }

        public bool Build { get; private set; }

        public string? DumpFile { get; private set; }

        public TimeSpan Timeout { get; private set; }

        public AppRun Run(string project, bool build, IReadOnlyDictionary<string, string> variables, TimeSpan timeout)
        {
            var dumpFile = variables["LaraSharp__RouteListFile"];
            WasRun = true;
            Project = project;
            Build = build;
            DumpFile = dumpFile;
            Timeout = timeout;
            action(project, dumpFile);
            return new AppRun(exitCode, output);
        }
    }
}
