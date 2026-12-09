using Xunit;

namespace ProjectName.Cli.Tests;

public sealed class GeneratorCommandTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("generators-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void MakeModel_WritesTheModelConfigurationAndContext()
    {
        var (exitCode, output, error) = Run("make:model", "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(
            ["Data/AppDbContext.cs", "Data/PostConfiguration.cs", "Models/Post.cs"],
            Files());
        Assert.Contains("Created ", output, StringComparison.Ordinal);
        Assert.Contains("Then add a migration", output, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeRequest_WritesOnlyTheRequest()
    {
        var (exitCode, output, error) = Run("make:request", "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(["Requests/PostRequest.cs"], Files());
        Assert.Contains("App.Requests.PostRequest", output, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeController_WritesTheControllerAndContext()
    {
        var (exitCode, output, error) = Run("make:controller", "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(["Controllers/PostController.cs", "Data/AppDbContext.cs"], Files());
        Assert.Contains("make:model and make:request", output, StringComparison.Ordinal);
        Assert.Contains("\"/posts\"", output, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeTest_WritesOnlyTheTestsIntoTheTestDirectory()
    {
        var tests = Path.Combine(_root, "App.Tests");
        Directory.CreateDirectory(tests);

        var (exitCode, output, error) = Run("make:test", "Post", "--tests", tests);

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(["App.Tests/PostResourceTests.cs"], Files());
        Assert.Contains("namespace App.Tests;", File.ReadAllText(Path.Combine(tests, "PostResourceTests.cs")), StringComparison.Ordinal);
        Assert.Contains("/posts", output, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeTest_UsesTheGivenNamespace()
    {
        var tests = Path.Combine(_root, "Tests");
        Directory.CreateDirectory(tests);

        var (exitCode, _, _) = Run("make:test", "Post", "--tests", tests, "--test-namespace", "My.Tests");

        Assert.Equal(0, exitCode);
        Assert.Contains("namespace My.Tests;", File.ReadAllText(Path.Combine(tests, "PostResourceTests.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSeparateCommandsWriteTheSameFilesAsMakeResource()
    {
        var combined = Directory.CreateDirectory(Path.Combine(_root, "combined", "App")).FullName;
        var combinedTests = Directory.CreateDirectory(Path.Combine(_root, "combined", "App.Tests")).FullName;
        var separate = Directory.CreateDirectory(Path.Combine(_root, "separate", "App")).FullName;
        var separateTests = Directory.CreateDirectory(Path.Combine(_root, "separate", "App.Tests")).FullName;

        Assert.Equal(0, Run("make:resource", "Post", "--project", combined, "--tests", combinedTests).ExitCode);
        Assert.Equal(0, Run("make:model", "Post", "--project", separate).ExitCode);
        Assert.Equal(0, Run("make:request", "Post", "--project", separate).ExitCode);
        Assert.Equal(0, Run("make:controller", "Post", "--project", separate).ExitCode);
        Assert.Equal(0, Run("make:test", "Post", "--tests", separateTests).ExitCode);

        foreach (var file in Directory.EnumerateFiles(Path.Combine(_root, "combined"), "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(Path.Combine(_root, "combined"), file);
            Assert.Equal(
                File.ReadAllText(file),
                File.ReadAllText(Path.Combine(_root, "separate", relative)));
        }

        Assert.Equal(
            Directory.EnumerateFiles(Path.Combine(_root, "combined"), "*", SearchOption.AllDirectories).Count(),
            Directory.EnumerateFiles(Path.Combine(_root, "separate"), "*", SearchOption.AllDirectories).Count());
    }

    [Fact]
    public void ModelThenController_ReusesTheContext()
    {
        Assert.Equal(0, Run("make:model", "Post", "--project", _root, "--namespace", "App").ExitCode);

        var (exitCode, output, _) = Run("make:controller", "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("AppDbContext.cs", output, StringComparison.Ordinal);
        Assert.Equal(1, Files().Count(file => file.EndsWith("AppDbContext.cs", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("make:model")]
    [InlineData("make:request")]
    [InlineData("make:controller")]
    public void DoesNotOverwrite(string command)
    {
        Assert.Equal(0, Run(command, "Post", "--project", _root, "--namespace", "App").ExitCode);
        var before = Files();

        var (exitCode, _, error) = Run(command, "Post", "--project", _root, "--namespace", "App");

        Assert.Equal(1, exitCode);
        Assert.Contains("already exists", error, StringComparison.Ordinal);
        Assert.Equal(before, Files());
    }

    [Theory]
    [InlineData("make:model", "post")]
    [InlineData("make:request", "../Post")]
    [InlineData("make:controller", "Task")]
    public void RejectsUnusableNames(string command, string name)
    {
        var (exitCode, _, error) = Run(command, name, "--project", _root);

        Assert.Equal(1, exitCode);
        Assert.NotEmpty(error);
        Assert.Empty(Files());
    }

    [Theory]
    [InlineData("make:model", "Post", "--project")]
    [InlineData("make:model", "Post", "--tests", "x")]
    [InlineData("make:request", "Post", "--test-namespace", "x")]
    [InlineData("make:test", "Post", "--project", "x")]
    [InlineData("make:test", "Post", "--tests")]
    public void RejectsOptionsThatTheCommandDoesNotTake(params string[] args)
    {
        var (exitCode, output, error) = Run(args);

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains($"Usage: {args[0]} <Name>", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("make:model", "--project")]
    [InlineData("make:request", "--project")]
    [InlineData("make:controller", "--project")]
    [InlineData("make:test", "--tests")]
    public void RequiresAnExistingDirectory(string command, string option)
    {
        var (exitCode, _, error) = Run(command, "Post", option, Path.Combine(_root, "missing"));

        Assert.Equal(1, exitCode);
        Assert.Contains($"{option} must name an existing directory.", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("make:model")]
    [InlineData("make:request")]
    [InlineData("make:controller")]
    [InlineData("make:test")]
    public void IsListedAndHasHelp(string command)
    {
        var (listCode, list, _) = Run("list");
        var (helpCode, help, _) = Run(command, "--help");

        Assert.Equal(0, listCode);
        Assert.Contains(command, list, StringComparison.Ordinal);
        Assert.Equal(0, helpCode);
        Assert.Contains($"Usage: projectname {command} <Name>", help, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_RejectsEmptyParts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ResourceGenerator.Generate(new ResourceOptions("Post", _root, "App"), 0));
    }

    [Fact]
    public void Generate_RequiresATestDirectoryForTheTestPart()
    {
        Assert.Throws<ArgumentException>(
            () => ResourceGenerator.Generate(new ResourceOptions("Post", _root, "App"), ResourceParts.Test));
    }

    private string[] Files() =>
        Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(_root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CliApplication.Run(args, output, error);
        return (exitCode, output.ToString().ReplaceLineEndings("\n"), error.ToString());
    }
}
