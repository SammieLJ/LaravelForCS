using System.Text.RegularExpressions;

namespace ProjectName.Cli;

/// <summary>Generates the files of a resource.</summary>
public static partial class ResourceGenerator
{
    private static readonly string[] ReservedNames = ["Program", "Results", "Task"];

    /// <summary>Writes all the resource files. Nothing is written when any target already exists.</summary>
    /// <remarks>The test file is written only when a test directory is given.</remarks>
    /// <returns>The paths of the created files.</returns>
    public static IReadOnlyList<string> Generate(ResourceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return Generate(
            options,
            options.TestDirectory is null ? ResourceParts.All & ~ResourceParts.Test : ResourceParts.All);
    }

    /// <summary>Writes the selected parts of a resource. Nothing is written when any target already exists.</summary>
    /// <remarks>
    /// <see cref="ResourceParts.Model"/> also writes the entity configuration that registers the model with the
    /// context. The shared <c>AppDbContext</c> is written with the model or the controller when it is missing.
    /// </remarks>
    /// <returns>The paths of the created files.</returns>
    public static IReadOnlyList<string> Generate(ResourceOptions options, ResourceParts parts)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (parts == 0 || (parts & ~ResourceParts.All) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(parts), parts, "Select at least one valid part.");
        }

        if (!NamePattern().IsMatch(options.Name) || ReservedNames.Contains(options.Name))
        {
            throw new ArgumentException($"'{options.Name}' is not a usable resource name. Use PascalCase, for example BlogPost.");
        }

        foreach (var value in new[] { options.Namespace, options.TestNamespace })
        {
            if (value is not null && !NamespacePattern().IsMatch(value))
            {
                throw new ArgumentException($"'{value}' is not a valid namespace.");
            }
        }

        var name = options.Name;
        var files = new List<(string Template, string Path)>();

        if (parts.HasFlag(ResourceParts.Model))
        {
            files.Add(("Model", Path.Combine(options.ProjectDirectory, "Models", $"{name}.cs")));
            files.Add(("Configuration", Path.Combine(options.ProjectDirectory, "Data", $"{name}Configuration.cs")));
        }

        if (parts.HasFlag(ResourceParts.Request))
        {
            files.Add(("Request", Path.Combine(options.ProjectDirectory, "Requests", $"{name}Request.cs")));
        }

        if (parts.HasFlag(ResourceParts.Controller))
        {
            files.Add(("Controller", Path.Combine(options.ProjectDirectory, "Controllers", $"{name}Controller.cs")));
        }

        if (parts.HasFlag(ResourceParts.Test))
        {
            if (options.TestDirectory is null)
            {
                throw new ArgumentException("A test directory is required for the test.");
            }

            if (options.TestNamespace is null)
            {
                throw new ArgumentException("A test namespace is required with a test directory.");
            }

            files.Add(("Test", Path.Combine(options.TestDirectory, $"{name}ResourceTests.cs")));
        }

        var existing = files.FirstOrDefault(file => File.Exists(file.Path));
        if (existing.Path is not null)
        {
            throw new IOException($"'{existing.Path}' already exists.");
        }

        // The context is shared by all resources, so it is only created when missing.
        var context = Path.Combine(options.ProjectDirectory, "Data", "AppDbContext.cs");
        if ((parts.HasFlag(ResourceParts.Model) || parts.HasFlag(ResourceParts.Controller)) && !File.Exists(context))
        {
            files.Add(("Context", context));
        }

        foreach (var file in files)
        {
            var content = ReadTemplate(file.Template)
                .Replace("{{Namespace}}", options.Namespace)
                .Replace("{{TestNamespace}}", options.TestNamespace)
                .Replace("{{Name}}", name)
                .Replace("{{route}}", RouteFor(name));

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file.Path))!);
            File.WriteAllText(file.Path, content);
        }

        return files.Select(file => file.Path).ToArray();
    }

    /// <summary>Returns the plural kebab-case path segment, using simple English rules.</summary>
    public static string RouteFor(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var kebab = WordBoundary().Replace(name, "-").ToLowerInvariant();

        if (kebab.Length > 1 && kebab[^1] == 'y' && !"aeiou".Contains(kebab[^2]))
        {
            return kebab[..^1] + "ies";
        }

        string[] sibilants = ["s", "x", "z", "ch", "sh"];
        return sibilants.Any(ending => kebab.EndsWith(ending, StringComparison.Ordinal))
            ? kebab + "es"
            : kebab + "s";
    }

    internal static string ReadTemplate(string name)
    {
        using var stream = typeof(ResourceGenerator).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Template '{name}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*$")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"^[A-Za-z_]\w*(\.[A-Za-z_]\w*)*$")]
    private static partial Regex NamespacePattern();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordBoundary();
}

/// <summary>Input for <see cref="ResourceGenerator"/>.</summary>
public sealed record ResourceOptions(
    string Name,
    string ProjectDirectory,
    string Namespace,
    string? TestDirectory = null,
    string? TestNamespace = null);

/// <summary>The files of a resource that can be generated separately.</summary>
[Flags]
public enum ResourceParts
{
    /// <summary>The model and its entity configuration.</summary>
    Model = 1,

    /// <summary>The form request.</summary>
    Request = 2,

    /// <summary>The controller.</summary>
    Controller = 4,

    /// <summary>The integration tests.</summary>
    Test = 8,

    /// <summary>All parts.</summary>
    All = Model | Request | Controller | Test,
}
