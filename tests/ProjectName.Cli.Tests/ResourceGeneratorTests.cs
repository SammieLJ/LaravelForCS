using Xunit;

namespace ProjectName.Cli.Tests;

public sealed class ResourceGeneratorTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("resource-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    // The sample is compiled and tested, so matching it verifies the templates.
    [Fact]
    public void Generate_MatchesTheCompiledSample()
    {
        var created = ResourceGenerator.Generate(new ResourceOptions(
            "Post", _root, "ProjectName.Web", Path.Combine(_root, "Tests"), "ProjectName.Hosting.Tests"));

        var repository = RepositoryRoot();
        Assert.Equal(6, created.Count);
        foreach (var path in created)
        {
            var relative = Path.GetRelativePath(_root, path);
            var expected = relative.StartsWith("Tests", StringComparison.Ordinal)
                ? Path.Combine(repository, "tests", "ProjectName.Hosting.Tests", Path.GetFileName(path))
                : Path.Combine(repository, "samples", "ProjectName.Web", relative);

            Assert.Equal(File.ReadAllText(expected).ReplaceLineEndings("\n"), File.ReadAllText(path));
        }
    }

    [Fact]
    public void Generate_DoesNotOverwrite()
    {
        var options = new ResourceOptions("Post", _root, "App");
        ResourceGenerator.Generate(options);

        Assert.Throws<IOException>(() => ResourceGenerator.Generate(options));
    }

    [Fact]
    public void Generate_ReusesTheExistingContext()
    {
        ResourceGenerator.Generate(new ResourceOptions("Post", _root, "App"));

        var created = ResourceGenerator.Generate(new ResourceOptions("Tag", _root, "App"));

        Assert.DoesNotContain(created, path => path.EndsWith("AppDbContext.cs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("post")]
    [InlineData("../Post")]
    [InlineData("Task")]
    public void Run_RejectsUnusableNames(string name)
    {
        var exitCode = CliApplication.Run(
            ["make:resource", name, "--project", _root], TextWriter.Null, TextWriter.Null);

        Assert.Equal(1, exitCode);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Theory]
    [InlineData("Post", "posts")]
    [InlineData("BlogPost", "blog-posts")]
    [InlineData("Category", "categories")]
    [InlineData("Box", "boxes")]
    [InlineData("Day", "days")]
    public void RouteFor_Pluralizes(string name, string route) =>
        Assert.Equal(route, ResourceGenerator.RouteFor(name));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ProjectName.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
