using Xunit;

namespace LaraSharp.Cli.Tests;

public sealed class NewCommandTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("new-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CreatesTheApplicationAndTheSampleResource()
    {
        var (exitCode, output, error) = Run("new", "Blog", "--output", _root, "--framework-version", "1.2.3");

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Equal(
            [
                "Blog/.gitignore",
                "Blog/Blog.csproj",
                "Blog/Controllers/PostController.cs",
                "Blog/Data/AppDbContext.cs",
                "Blog/Data/PostConfiguration.cs",
                "Blog/Models/Post.cs",
                "Blog/Program.cs",
                "Blog/Properties/launchSettings.json",
                "Blog/Requests/PostRequest.cs",
                "Blog/appsettings.Development.json",
                "Blog/appsettings.json",
            ],
            Files());
        Assert.Contains("dotnet run --project", output, StringComparison.Ordinal);
    }

    // Creating the database on start is a convenience for trying things out, so only Development gets it.
    [Fact]
    public void CreatesTheDatabaseOnStartOnlyInDevelopment()
    {
        Run("new", "Blog", "--output", _root, "--framework-version", "1.0.0");

        var settings = File.ReadAllText(Path.Combine(_root, "Blog", "appsettings.json"));
        var development = File.ReadAllText(Path.Combine(_root, "Blog", "appsettings.Development.json"));
        var launch = File.ReadAllText(Path.Combine(_root, "Blog", "Properties", "launchSettings.json"));

        Assert.DoesNotContain("EnsureCreated", settings, StringComparison.Ordinal);
        Assert.Contains("\"EnsureCreated\": true", development, StringComparison.Ordinal);
        Assert.Contains("\"ASPNETCORE_ENVIRONMENT\": \"Development\"", launch, StringComparison.Ordinal);
    }

    [Fact]
    public void DeniesAnonymousAccessByDefault_AndWritesNoSigningKey()
    {
        Run("new", "Blog", "--output", _root, "--framework-version", "1.0.0");

        var program = File.ReadAllText(Path.Combine(_root, "Blog", "Program.cs"));
        var project = File.ReadAllText(Path.Combine(_root, "Blog", "Blog.csproj"));

        Assert.Contains("options.RequireAuthenticatedUserByDefault();", program, StringComparison.Ordinal);
        Assert.Contains("app.UseLaraSharpSecurityDefaults();", program, StringComparison.Ordinal);
        Assert.Contains("LaraSharp.Authentication", project, StringComparison.Ordinal);
        Assert.Contains("<UserSecretsId>", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SigningKey", ReadAll(), StringComparison.Ordinal);
    }

    [Fact]
    public void UsesTheNameAsTheNamespace()
    {
        Run("new", "Acme.Blog", "--output", _root, "--framework-version", "1.0.0");

        var program = File.ReadAllText(Path.Combine(_root, "Acme.Blog", "Program.cs"));
        Assert.Contains("using Acme.Blog.Controllers;", program, StringComparison.Ordinal);
        Assert.Contains("Hello from Acme.Blog!", program, StringComparison.Ordinal);
        Assert.Contains(
            "namespace Acme.Blog.Models;",
            File.ReadAllText(Path.Combine(_root, "Acme.Blog", "Models", "Post.cs")),
            StringComparison.Ordinal);
        Assert.DoesNotContain("{{", ReadAll(), StringComparison.Ordinal);
    }

    [Fact]
    public void WritesPackageReferences_ForAFrameworkVersion()
    {
        Run("new", "Blog", "--output", _root, "--framework-version", "1.2.3-preview.1");

        var project = File.ReadAllText(Path.Combine(_root, "Blog", "Blog.csproj"));
        foreach (var package in new[] { "Authentication", "Data", "Hosting", "Http", "Routing" })
        {
            Assert.Contains(
                $"<PackageReference Include=\"LaraSharp.{package}\" Version=\"1.2.3-preview.1\" />",
                project,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain("ProjectReference", project, StringComparison.Ordinal);
        Assert.Contains("Microsoft.EntityFrameworkCore.Sqlite", project, StringComparison.Ordinal);
        Assert.Contains("Microsoft.EntityFrameworkCore.Design", project, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", project, StringComparison.Ordinal);
    }

    [Fact]
    public void DefaultsToTheVersionOfTheTool()
    {
        var (exitCode, _, _) = Run("new", "Blog", "--output", _root);

        Assert.Equal(0, exitCode);
        Assert.Matches(
            @"LaraSharp\.Hosting"" Version=""\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?""",
            File.ReadAllText(Path.Combine(_root, "Blog", "Blog.csproj")));
    }

    [Fact]
    public void WritesRelativeProjectReferences_ForAFrameworkPath()
    {
        var framework = FakeFramework();

        var (exitCode, _, error) = Run("new", "Blog", "--output", Path.Combine(_root, "apps"), "--framework-path", framework);

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        var project = File.ReadAllText(Path.Combine(_root, "apps", "Blog", "Blog.csproj"));
        Assert.Contains(
            "<ProjectReference Include=\"../../framework/src/LaraSharp.Hosting/LaraSharp.Hosting.csproj\" />",
            project,
            StringComparison.Ordinal);
        Assert.DoesNotContain("PackageReference Include=\"LaraSharp.", project, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsAFrameworkPathThatIsNotTheFramework()
    {
        var (exitCode, _, error) = Run("new", "Blog", "--output", _root, "--framework-path", _root);

        Assert.Equal(1, exitCode);
        Assert.Contains("--framework-path must be the framework's root directory", error, StringComparison.Ordinal);
        Assert.Empty(Files());
    }

    [Fact]
    public void RejectsBothFrameworkOptions()
    {
        var (exitCode, _, error) = Run(
            "new", "Blog", "--output", _root, "--framework-path", _root, "--framework-version", "1.0.0");

        Assert.Equal(1, exitCode);
        Assert.Contains("either --framework-path or --framework-version", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("latest")]
    [InlineData("1.0.0;evil")]
    public void RejectsAnInvalidVersion(string version)
    {
        var (exitCode, _, error) = Run("new", "Blog", "--output", _root, "--framework-version", version);

        Assert.Equal(1, exitCode);
        Assert.Contains("not a valid package version", error, StringComparison.Ordinal);
        Assert.Empty(Files());
    }

    [Theory]
    [InlineData("1Blog")]
    [InlineData("my blog")]
    [InlineData("../Blog")]
    [InlineData("Blog/Sub")]
    [InlineData("Blog.")]
    [InlineData("Blog-App")]
    public void RejectsUnusableNames(string name)
    {
        var (exitCode, _, error) = Run("new", name, "--output", _root, "--framework-version", "1.0.0");

        Assert.Equal(1, exitCode);
        Assert.Contains("not a usable project name", error, StringComparison.Ordinal);
        Assert.Empty(Files());
    }

    [Theory]
    [InlineData("Post")]
    [InlineData("Task")]
    [InlineData("LaraSharp")]
    [InlineData("System.Blog")]
    public void RejectsNamesThatClashWithGeneratedCode(string name)
    {
        var (exitCode, _, error) = Run("new", name, "--output", _root, "--framework-version", "1.0.0");

        Assert.Equal(1, exitCode);
        Assert.Contains("clashes", error, StringComparison.Ordinal);
        Assert.Empty(Files());
    }

    [Fact]
    public void DoesNotWriteIntoANonEmptyDirectory()
    {
        var directory = Directory.CreateDirectory(Path.Combine(_root, "Blog")).FullName;
        File.WriteAllText(Path.Combine(directory, "keep.txt"), "mine");

        var (exitCode, _, error) = Run("new", "Blog", "--output", _root, "--framework-version", "1.0.0");

        Assert.Equal(1, exitCode);
        Assert.Contains("already exists and is not empty", error, StringComparison.Ordinal);
        Assert.Equal(["Blog/keep.txt"], Files());
    }

    [Fact]
    public void AcceptsAnExistingEmptyDirectory()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Blog"));

        var (exitCode, _, _) = Run("new", "Blog", "--output", _root, "--framework-version", "1.0.0");

        Assert.Equal(0, exitCode);
    }

    [Theory]
    [InlineData("new")]
    [InlineData("new Blog --output")]
    [InlineData("new Blog --unknown x")]
    [InlineData("new Blog --output a --output b")]
    public void RejectsBadArgumentsWithUsage(string commandLine)
    {
        var (exitCode, output, error) = Run(commandLine.Split(' '));

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("Usage: new <Name>", error, StringComparison.Ordinal);
    }

    [Fact]
    public void IsListedAndHasHelp()
    {
        using var list = new StringWriter();
        using var help = new StringWriter();

        Assert.Equal(0, CliApplication.Run(["list"], list, TextWriter.Null));
        Assert.Equal(0, CliApplication.Run(["new", "--help"], help, TextWriter.Null));

        Assert.Contains("new ", list.ToString(), StringComparison.Ordinal);
        Assert.Contains("Usage: larasharp new <Name>", help.ToString(), StringComparison.Ordinal);
    }

    // Matches the sample: what `new` writes for the resource is what make:resource writes.
    [Fact]
    public void TheResourceMatchesMakeResource()
    {
        Run("new", "Blog", "--output", _root, "--framework-version", "1.0.0");
        var other = Directory.CreateDirectory(Path.Combine(_root, "other", "Blog")).FullName;
        Assert.Equal(0, Run("make:resource", "Post", "--project", other).ExitCode);

        foreach (var relative in new[] { "Models/Post.cs", "Controllers/PostController.cs", "Data/AppDbContext.cs", "Requests/PostRequest.cs" })
        {
            Assert.Equal(
                File.ReadAllText(Path.Combine(other, relative)),
                File.ReadAllText(Path.Combine(_root, "Blog", relative)));
        }
    }

    private string FakeFramework()
    {
        var framework = Path.Combine(_root, "framework");
        foreach (var project in new[] { "Authentication", "Data", "Hosting", "Http", "Routing" })
        {
            var directory = Directory.CreateDirectory(Path.Combine(framework, "src", $"LaraSharp.{project}")).FullName;
            File.WriteAllText(Path.Combine(directory, $"LaraSharp.{project}.csproj"), "<Project />");
        }

        return framework;
    }

    private string[] Files() =>
        Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(_root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

    private string ReadAll() =>
        string.Concat(Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Select(File.ReadAllText));

    private static (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CliApplication.Run(args, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }
}
