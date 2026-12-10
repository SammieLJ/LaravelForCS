using Xunit;

namespace ProjectName.Cli.Tests;

public sealed class EfCommandTests : IDisposable
{
    private readonly string _project = Directory.CreateTempSubdirectory("ef-").FullName;

    public void Dispose() => Directory.Delete(_project, recursive: true);

    [Fact]
    public void MakeMigration_RunsMigrationsAdd()
    {
        var runner = new FakeRunner();

        var (exitCode, _, error) = RunMakeMigration(runner, "CreatePosts", "--project", _project);

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(3, runner.Calls.Count);
        Assert.Equal(["ef", "--version"], runner.Calls[0].Arguments);
        Assert.Equal(["build", Path.GetFullPath(_project), "--nologo"], runner.Calls[1].Arguments);
        Assert.Equal(
            ["ef", "migrations", "add", "CreatePosts", "--project", Path.GetFullPath(_project), "--no-build"],
            runner.Calls[2].Arguments);
        Assert.Equal(Path.GetFullPath(_project), runner.Calls[2].WorkingDirectory);
    }

    [Fact]
    public void Migrate_RunsDatabaseUpdate()
    {
        var runner = new FakeRunner();

        var (exitCode, _, _) = RunMigrate(runner, "--project", _project);

        Assert.Equal(0, exitCode);
        Assert.Equal(
            ["ef", "database", "update", "--project", Path.GetFullPath(_project), "--no-build"],
            runner.Calls[2].Arguments);
    }

    [Fact]
    public void PassesTheContextAndNoBuild()
    {
        var runner = new FakeRunner();

        RunMigrate(runner, "--project", _project, "--context", "AppDbContext", "--no-build");

        // --no-build skips the build the tool would otherwise do first.
        Assert.Equal(2, runner.Calls.Count);
        Assert.Equal(
            ["ef", "database", "update", "--project", Path.GetFullPath(_project), "--context", "AppDbContext", "--no-build"],
            runner.Calls[1].Arguments);
    }

    [Fact]
    public void BuildsTheProjectBeforeRunningDotnetEf()
    {
        var runner = new FakeRunner();

        RunMigrate(runner, "--project", _project);

        Assert.Equal("--version", runner.Calls[0].Arguments[1]);
        Assert.Equal("build", runner.Calls[1].Arguments[0]);
        Assert.Equal("ef", runner.Calls[2].Arguments[0]);
    }

    [Fact]
    public void DoesNotRunDotnetEf_WhenTheBuildFails()
    {
        var runner = new FakeRunner { BuildExitCode = 1 };

        var (exitCode, _, error) = RunMigrate(runner, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("could not be built", error, StringComparison.Ordinal);
        Assert.Equal(2, runner.Calls.Count);
    }

    [Fact]
    public void AcceptsAProjectFile()
    {
        var file = Path.Combine(_project, "App.csproj");
        File.WriteAllText(file, "<Project />");
        var runner = new FakeRunner();

        var (exitCode, _, _) = RunMigrate(runner, "--project", file);

        Assert.Equal(0, exitCode);
        Assert.Equal(Path.GetFullPath(_project), runner.Calls[2].WorkingDirectory);
        Assert.Contains(Path.GetFullPath(file), runner.Calls[2].Arguments);
    }

    [Fact]
    public void ExplainsHowToInstallDotnetEf_WhenItIsMissing()
    {
        var runner = new FakeRunner { VersionExitCode = 1 };

        var (exitCode, _, error) = RunMigrate(runner, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("dotnet tool install --global dotnet-ef", error, StringComparison.Ordinal);
        Assert.Contains("Microsoft.EntityFrameworkCore.Design", error, StringComparison.Ordinal);
        Assert.Single(runner.Calls);
    }

    [Fact]
    public void ReportsThatDotnetCouldNotBeStarted()
    {
        var runner = new FakeRunner { VersionExitCode = null };

        var (exitCode, _, error) = RunMigrate(runner, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("dotnet tool install --global dotnet-ef", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ReturnsOne_WhenDotnetEfFails()
    {
        var runner = new FakeRunner { EfExitCode = 134, EfError = "Build failed." };

        var (exitCode, _, error) = RunMigrate(runner, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("Build failed.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ForwardsTheOutputOfDotnetEf()
    {
        var runner = new FakeRunner { EfOutput = "Done." };

        var (exitCode, output, _) = RunMigrate(runner, "--project", _project);

        Assert.Equal(0, exitCode);
        Assert.Contains("Done.", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("createPosts")]
    [InlineData("Create Posts")]
    [InlineData("Create-Posts")]
    [InlineData("../Create")]
    [InlineData("1Create")]
    public void MakeMigration_RejectsUnusableNames(string name)
    {
        var runner = new FakeRunner();

        var (exitCode, _, error) = RunMakeMigration(runner, name, "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("not a usable migration name", error, StringComparison.Ordinal);
        Assert.Empty(runner.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("--project x")]
    [InlineData("CreatePosts")]
    [InlineData("CreatePosts --unknown")]
    [InlineData("CreatePosts --project")]
    [InlineData("CreatePosts --project x --project y")]
    public void MakeMigration_RejectsBadArgumentsWithUsage(string commandLine)
    {
        var runner = new FakeRunner();
        var arguments = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var (exitCode, _, error) = RunMakeMigration(runner, arguments);

        Assert.Equal(1, exitCode);
        Assert.Contains("Usage: make:migration <Name> --project", error, StringComparison.Ordinal);
        Assert.Empty(runner.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("CreatePosts")]
    [InlineData("--project")]
    [InlineData("--unknown")]
    public void Migrate_RejectsBadArgumentsWithUsage(string commandLine)
    {
        var runner = new FakeRunner();
        var arguments = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var (exitCode, _, error) = RunMigrate(runner, arguments);

        Assert.Equal(1, exitCode);
        Assert.Contains("Usage: migrate --project", error, StringComparison.Ordinal);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public void RequiresAnExistingProject()
    {
        var runner = new FakeRunner();

        var (exitCode, _, error) = RunMigrate(runner, "--project", Path.Combine(_project, "missing"));

        Assert.Equal(1, exitCode);
        Assert.Contains("--project must name an existing", error, StringComparison.Ordinal);
        Assert.Empty(runner.Calls);
    }

    [Theory]
    [InlineData("make:migration")]
    [InlineData("migrate")]
    public void IsListedAndHasHelp(string command)
    {
        using var list = new StringWriter();
        using var help = new StringWriter();

        Assert.Equal(0, CliApplication.Run(["list"], list, TextWriter.Null));
        Assert.Equal(0, CliApplication.Run([command, "--help"], help, TextWriter.Null));

        Assert.Contains(command, list.ToString(), StringComparison.Ordinal);
        Assert.Contains($"Usage: projectname {command}", help.ToString(), StringComparison.Ordinal);
    }

    private static (int ExitCode, string Output, string Error) RunMakeMigration(FakeRunner runner, params string[] arguments) =>
        Run(new MakeMigrationCommand(runner), arguments);

    private static (int ExitCode, string Output, string Error) RunMigrate(FakeRunner runner, params string[] arguments) =>
        Run(new MigrateCommand(runner), arguments);

    private static (int ExitCode, string Output, string Error) Run(ICommand command, string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = command.Run(arguments, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class FakeRunner : IProcessRunner
    {
        public List<(string FileName, string[] Arguments, string WorkingDirectory)> Calls { get; } = [];

        public int? VersionExitCode { get; init; } = 0;

        public int? BuildExitCode { get; init; } = 0;

        public int? EfExitCode { get; init; }

        public string EfOutput { get; init; } = string.Empty;

        public string EfError { get; init; } = string.Empty;

        public int? Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TextWriter output, TextWriter error)
        {
            Calls.Add((fileName, [.. arguments], workingDirectory));

            if (arguments is ["ef", "--version"])
            {
                return VersionExitCode;
            }

            if (arguments is ["build", ..])
            {
                return BuildExitCode;
            }

            output.Write(EfOutput);
            error.Write(EfError);
            return EfExitCode ?? 0;
        }
    }
}
