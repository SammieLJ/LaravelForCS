using Xunit;

namespace ProjectName.Cli.Tests;

public sealed class CliApplicationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cli-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void NoArguments_ListsTheCommands() => AssertListsTheCommands();

    [Theory]
    [InlineData("list")]
    [InlineData("help")]
    [InlineData("--help")]
    [InlineData("-h")]
    public void ListsTheCommands(string command) => AssertListsTheCommands(command);

    [Fact]
    public void ListWorksWithoutAListCommandRegistered()
    {
        using var output = new StringWriter();

        var exitCode = CliApplication.Run([], new CommandRegistry(), output, TextWriter.Null);

        Assert.Equal(0, exitCode);
        Assert.Contains("Available commands:", output.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("make:resource --help")]
    [InlineData("make:resource -h")]
    [InlineData("help make:resource")]
    public void ShowsHelpForACommand(string commandLine)
    {
        var (exitCode, output, error) = Run(commandLine.Split(' '));

        Assert.Equal(0, exitCode);
        Assert.Contains("Usage: projectname make:resource <Name> --project <dir>", output, StringComparison.Ordinal);
        Assert.Empty(error);
    }

    [Fact]
    public void UnknownCommand_FailsAndSuggestsSimilarNames()
    {
        var (exitCode, output, error) = Run("make:resourc");

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("Command 'make:resourc' is not defined.", error, StringComparison.Ordinal);
        Assert.Contains("  make:resource", error, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownCommand_WithoutSimilarNames_OnlyPointsToList()
    {
        var (exitCode, _, error) = Run("deploy-everything-now");

        Assert.Equal(1, exitCode);
        Assert.DoesNotContain("Did you mean", error, StringComparison.Ordinal);
        Assert.Contains("projectname list", error, StringComparison.Ordinal);
    }

    [Fact]
    public void HelpForAnUnknownCommand_Fails()
    {
        var (exitCode, _, error) = Run("help", "nope");

        Assert.Equal(1, exitCode);
        Assert.Contains("Command 'nope' is not defined.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ListRejectsArguments()
    {
        var (exitCode, output, error) = Run("list", "extra");

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("Usage: projectname list", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("make:resource")]
    [InlineData("make:resource Post --project")]
    [InlineData("make:resource Post --unknown x")]
    public void MakeResource_RejectsBadArgumentsWithUsage(string commandLine)
    {
        var (exitCode, output, error) = Run(commandLine.Split(' '));

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("Usage: make:resource <Name> --project <dir>", error, StringComparison.Ordinal);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public void MakeResource_RequiresTheProjectOption()
    {
        var (exitCode, _, error) = Run("make:resource", "Post");

        Assert.Equal(1, exitCode);
        Assert.Contains("--project must name an existing directory.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeResource_RejectsRepeatedOptions()
    {
        var (exitCode, _, error) = Run("make:resource", "Post", "--project", _root, "--project", _root);

        Assert.Equal(1, exitCode);
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public void MakeResource_RequiresAnExistingProjectDirectory()
    {
        var (exitCode, _, error) = Run("make:resource", "Post", "--project", Path.Combine(_root, "missing"));

        Assert.Equal(1, exitCode);
        Assert.Contains("--project must name an existing directory.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeResource_CreatesFilesAndPrintsNextSteps()
    {
        var (exitCode, output, error) = Run("make:resource", "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.True(File.Exists(Path.Combine(_root, "Controllers", "PostController.cs")));
        Assert.Contains("Created ", output, StringComparison.Ordinal);
        Assert.Contains("app.MapResource<App.Controllers.PostController", output, StringComparison.Ordinal);
        Assert.Contains("\"/posts\"", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Registry_RejectsDuplicateNames()
    {
        var registry = CommandRegistry.CreateDefault();

        Assert.Throws<ArgumentException>(() => registry.Register(new MakeResourceCommand()));
    }

    [Fact]
    public void Registry_RunsCustomCommands()
    {
        var registry = new CommandRegistry();
        registry.Register(new EchoCommand());
        using var output = new StringWriter();

        var exitCode = CliApplication.Run(["echo", "a", "b"], registry, output, TextWriter.Null);

        Assert.Equal(0, exitCode);
        Assert.Equal("a b", output.ToString().Trim());
    }

    private static void AssertListsTheCommands(params string[] args)
    {
        var (exitCode, output, error) = Run(args);

        Assert.Equal(0, exitCode);
        Assert.Contains("Available commands:", output, StringComparison.Ordinal);
        Assert.Contains("list", output, StringComparison.Ordinal);
        Assert.Contains("make:resource", output, StringComparison.Ordinal);
        Assert.Empty(error);
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CliApplication.Run(args, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class EchoCommand : ICommand
    {
        public string Name => "echo";

        public string Description => "Writes its arguments.";

        public string Usage => "echo <text>";

        public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
        {
            output.WriteLine(string.Join(' ', arguments));
            return 0;
        }
    }
}
