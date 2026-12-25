using Xunit;

namespace LaraSharp.Cli.Tests;

// The Blog sample starts from what `new` and `make:resource` write, so it must not drift from the templates.
// Only the post controller and Program.cs are extended by hand (cache, event, policies).
public sealed class BlogSampleTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("blog-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void TheResourcesMatchMakeResource_ExceptTheExtendedPostController()
    {
        var project = Directory.CreateDirectory(Path.Combine(_root, "Blog")).FullName;
        var tests = Directory.CreateDirectory(Path.Combine(_root, "Blog.Tests")).FullName;

        foreach (var name in new[] { "Post", "Category" })
        {
            Assert.Equal(
                0,
                CliApplication.Run(
                    ["make:resource", name, "--project", project, "--tests", tests], TextWriter.Null, TextWriter.Null));
        }

        var repository = RepositoryRoot();
        var generated = Directory.EnumerateFiles(_root, "*.cs", SearchOption.AllDirectories).ToArray();
        Assert.Equal(11, generated.Length);

        var extended = Path.Combine("Blog", "Controllers", "PostController.cs");
        foreach (var path in generated)
        {
            var relative = Path.GetRelativePath(_root, path);
            if (relative == extended)
            {
                continue;
            }

            var expected = relative.StartsWith("Blog.Tests", StringComparison.Ordinal)
                ? Path.Combine(repository, "tests", relative)
                : Path.Combine(repository, "samples", relative);

            Assert.Equal(File.ReadAllText(expected).ReplaceLineEndings("\n"), File.ReadAllText(path));
        }
    }

    [Fact]
    public void ProgramKeepsEveryLineThatNewWrites_InTheSameOrder()
    {
        Assert.Equal(
            0,
            CliApplication.Run(
                ["new", "Blog", "--output", _root, "--framework-version", "1.0.0"], TextWriter.Null, TextWriter.Null));

        var sample = File.ReadAllLines(Path.Combine(RepositoryRoot(), "samples", "Blog", "Program.cs"));
        var position = 0;
        foreach (var line in File.ReadAllLines(Path.Combine(_root, "Blog", "Program.cs")).Where(line => line.Length > 0))
        {
            while (position < sample.Length && !Keeps(sample[position], line))
            {
                position++;
            }

            Assert.True(position < sample.Length, $"samples/Blog/Program.cs lost or reordered: {line}");
            position++;
        }

        foreach (var relative in new[] { "appsettings.json", "appsettings.Development.json", "Properties/launchSettings.json" })
        {
            Assert.Equal(
                File.ReadAllText(Path.Combine(_root, "Blog", relative)).ReplaceLineEndings("\n"),
                File.ReadAllText(Path.Combine(RepositoryRoot(), "samples", "Blog", relative)).ReplaceLineEndings("\n"));
        }
    }

    // The sample may add a resource policy to a mapped resource; nothing else may change a generated line.
    private static bool Keeps(string sample, string generated) =>
        sample == generated
        || (generated.StartsWith("app.MapResource", StringComparison.Ordinal)
            && sample.StartsWith(generated[..^1] + ".AuthorizeResource(", StringComparison.Ordinal));

    [Fact]
    public void TheSampleHasTheTwoResources()
    {
        var program = File.ReadAllText(Path.Combine(RepositoryRoot(), "samples", "Blog", "Program.cs"));

        Assert.Contains("\"/posts\"", program, StringComparison.Ordinal);
        Assert.Contains("\"/categories\"", program, StringComparison.Ordinal);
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
}
