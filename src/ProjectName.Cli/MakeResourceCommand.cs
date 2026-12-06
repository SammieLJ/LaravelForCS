namespace ProjectName.Cli;

/// <summary>Generates the files of a database-backed resource.</summary>
public sealed class MakeResourceCommand : ICommand
{
    /// <inheritdoc />
    public string Name => "make:resource";

    /// <inheritdoc />
    public string Description => "Generates a model, request, controller and configuration for a resource.";

    /// <inheritdoc />
    public string Usage =>
        "make:resource <Name> --project <dir> [--namespace <ns>] [--tests <dir>] [--test-namespace <ns>]";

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
            if (arguments[index] is not ("--project" or "--namespace" or "--tests" or "--test-namespace")
                || !values.TryAdd(arguments[index], arguments[index + 1]))
            {
                error.WriteLine(usage);
                return 1;
            }
        }

        if (!values.TryGetValue("--project", out var project) || !Directory.Exists(project))
        {
            error.WriteLine("--project must name an existing directory.");
            return 1;
        }

        var tests = values.GetValueOrDefault("--tests");
        var options = new ResourceOptions(
            arguments[0],
            project,
            values.GetValueOrDefault("--namespace") ?? DirectoryName(project),
            tests,
            values.GetValueOrDefault("--test-namespace") ?? (tests is null ? null : DirectoryName(tests)));

        try
        {
            foreach (var path in ResourceGenerator.Generate(options))
            {
                output.WriteLine($"Created {path}");
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine(exception.Message);
            return 1;
        }

        var name = options.Name;
        output.WriteLine();
        output.WriteLine("Add to Program.cs, before Build() (register the context only once):");
        output.WriteLine(
            $"  builder.Services.AddProjectNameData<{options.Namespace}.Data.AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));");
        output.WriteLine($"  builder.Services.AddScoped<{options.Namespace}.Controllers.{name}Controller>();");
        output.WriteLine("After Build():");
        output.WriteLine(
            $"  app.MapResource<{options.Namespace}.Controllers.{name}Controller, {options.Namespace}.Requests.{name}Request>(\"/{ResourceGenerator.RouteFor(name)}\");");
        output.WriteLine("Then add a migration. See docs/data.md.");
        return 0;
    }

    private static string DirectoryName(string path) =>
        new DirectoryInfo(Path.GetFullPath(path)).Name;
}
