using System.Reflection;
using System.Text.RegularExpressions;

namespace LaraSharp.Cli;

/// <summary>Creates a runnable application with one sample resource.</summary>
/// <remarks>
/// The application references the framework either from a local checkout (<c>--framework-path</c>) or as
/// NuGet packages (<c>--framework-version</c>). The packages are not published yet, so use a checkout or a
/// local package source until they are.
/// </remarks>
public sealed partial class NewCommand : ICommand
{
    private static readonly string[] FrameworkProjects = ["Authentication", "Data", "Hosting", "Http", "Routing"];

    // The first part of the name becomes a namespace. These would hide types the generated code uses.
    private static readonly string[] ReservedNames = ["Post", "Program", "Results", "Task", "LaraSharp", "Microsoft", "System"];

    /// <inheritdoc />
    public string Name => "new";

    /// <inheritdoc />
    public string Description => "Creates a runnable application with a sample Post resource.";

    /// <inheritdoc />
    public string Usage =>
        "new <Name> [--output <dir>] [--framework-path <dir> | --framework-version <version>]";

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var usage = $"Usage: {Usage}";

        // A name followed by option/value pairs.
        if (arguments.Count < 1 || arguments.Count % 2 == 0)
        {
            error.WriteLine(usage);
            return 1;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 1; index < arguments.Count; index += 2)
        {
            if (arguments[index] is not ("--output" or "--framework-path" or "--framework-version")
                || !values.TryAdd(arguments[index], arguments[index + 1]))
            {
                error.WriteLine(usage);
                return 1;
            }
        }

        if (values.ContainsKey("--framework-path") && values.ContainsKey("--framework-version"))
        {
            error.WriteLine("Use either --framework-path or --framework-version, not both.");
            return 1;
        }

        var name = arguments[0];
        if (!AppNamePattern().IsMatch(name))
        {
            error.WriteLine($"'{name}' is not a usable project name. Use letters, digits and underscores, with dots between parts, for example Blog or Acme.Blog.");
            return 1;
        }

        if (ReservedNames.Contains(name.Split('.')[0], StringComparer.Ordinal))
        {
            error.WriteLine($"'{name}' cannot be used: its first part clashes with a name the generated code uses. Choose another name.");
            return 1;
        }

        var outputDirectory = Path.GetFullPath(values.GetValueOrDefault("--output") ?? ".");
        var projectDirectory = Path.Combine(outputDirectory, name);
        if (Directory.Exists(projectDirectory) && Directory.EnumerateFileSystemEntries(projectDirectory).Any())
        {
            error.WriteLine($"'{projectDirectory}' already exists and is not empty.");
            return 1;
        }

        string references;
        if (values.TryGetValue("--framework-path", out var frameworkPath))
        {
            var root = Path.GetFullPath(frameworkPath);
            var missing = FrameworkProjects
                .Select(project => FrameworkProject(root, project))
                .FirstOrDefault(path => !File.Exists(path));
            if (missing is not null)
            {
                error.WriteLine($"--framework-path must be the framework's root directory. '{missing}' was not found.");
                return 1;
            }

            references = string.Join(
                "\n",
                FrameworkProjects.Select(project =>
                    $"    <ProjectReference Include=\"{Path.GetRelativePath(projectDirectory, FrameworkProject(root, project)).Replace('\\', '/')}\" />"));
        }
        else
        {
            var version = values.GetValueOrDefault("--framework-version") ?? DefaultVersion();
            if (!VersionPattern().IsMatch(version))
            {
                error.WriteLine($"'{version}' is not a valid package version, for example 1.0.0 or 1.0.0-preview.1.");
                return 1;
            }

            references = string.Join(
                "\n",
                FrameworkProjects.Select(project =>
                    $"    <PackageReference Include=\"LaraSharp.{project}\" Version=\"{version}\" />"));
        }

        try
        {
            Directory.CreateDirectory(projectDirectory);

            var files = new (string Template, string Path)[]
            {
                ("ProjectFile", Path.Combine(projectDirectory, $"{name}.csproj")),
                ("AppProgram", Path.Combine(projectDirectory, "Program.cs")),
                ("AppSettings", Path.Combine(projectDirectory, "appsettings.json")),
                ("AppSettingsDevelopment", Path.Combine(projectDirectory, "appsettings.Development.json")),
                ("LaunchSettings", Path.Combine(projectDirectory, "Properties", "launchSettings.json")),
                ("GitIgnore", Path.Combine(projectDirectory, ".gitignore")),
            };

            // The resource is generated first: it fails without writing when a name is unusable.
            var created = ResourceGenerator.Generate(new ResourceOptions("Post", projectDirectory, name)).ToList();

            // Lets `dotnet user-secrets` keep the signing key outside the project folder.
            var secretsId = Guid.NewGuid().ToString("D");

            foreach (var file in files)
            {
                var content = ResourceGenerator.ReadTemplate(file.Template)
                    .Replace("{{Namespace}}", name)
                    .Replace("{{References}}", references)
                    .Replace("{{UserSecretsId}}", secretsId);
                Directory.CreateDirectory(Path.GetDirectoryName(file.Path)!);
                File.WriteAllText(file.Path, content);
                created.Add(file.Path);
            }

            foreach (var path in created)
            {
                output.WriteLine($"Created {path}");
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine(exception.Message);
            return 1;
        }

        output.WriteLine();
        output.WriteLine("Set a signing key (the application does not start without one), then run it:");
        output.WriteLine($"  dotnet user-secrets set \"Authentication:Jwt:SigningKey\" \"<at least 32 random characters>\" --project {projectDirectory}");
        output.WriteLine($"  dotnet run --project {projectDirectory}");
        output.WriteLine("/posts needs a bearer token; see docs/getting-started.md. In Development (what dotnet run uses) the application creates its SQLite database");
        output.WriteLine("on start (Database:EnsureCreated in appsettings.Development.json); outside Development it does not.");
        output.WriteLine("Use migrations for data you want to keep. See docs/data.md.");
        return 0;
    }

    private static string FrameworkProject(string root, string project) =>
        Path.Combine(root, "src", $"LaraSharp.{project}", $"LaraSharp.{project}.csproj");

    private static string DefaultVersion()
    {
        var version = typeof(NewCommand).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? version : version[..plus];
    }

    [GeneratedRegex(@"^[A-Za-z_]\w*(\.[A-Za-z_]\w*)*\z")]
    private static partial Regex AppNamePattern();

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?\z")]
    private static partial Regex VersionPattern();
}
