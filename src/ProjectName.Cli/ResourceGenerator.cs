using System.Text.RegularExpressions;

namespace ProjectName.Cli;

/// <summary>Generates the files of a resource.</summary>
public static partial class ResourceGenerator
{
    private static readonly string[] ReservedNames = ["Program", "Results", "Task"];

    /// <summary>Writes the resource files. Nothing is written when any target already exists.</summary>
    /// <returns>The paths of the created files.</returns>
    public static IReadOnlyList<string> Generate(ResourceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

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
        var files = new List<(string Template, string Path)>
        {
            ("Model", Path.Combine(options.ProjectDirectory, "Models", $"{name}.cs")),
            ("Configuration", Path.Combine(options.ProjectDirectory, "Data", $"{name}Configuration.cs")),
            ("Request", Path.Combine(options.ProjectDirectory, "Requests", $"{name}Request.cs")),
            ("Controller", Path.Combine(options.ProjectDirectory, "Controllers", $"{name}Controller.cs")),
        };

        if (options.TestDirectory is not null)
        {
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
        if (!File.Exists(context))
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

    private static string ReadTemplate(string name)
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
