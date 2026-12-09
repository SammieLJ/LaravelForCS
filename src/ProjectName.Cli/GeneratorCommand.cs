namespace ProjectName.Cli;

/// <summary>Base class of the commands that write files from templates.</summary>
public abstract class GeneratorCommand : ICommand
{
    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public abstract string Description { get; }

    /// <inheritdoc />
    public abstract string Usage { get; }

    /// <summary>Gets the parts this command writes.</summary>
    private protected abstract ResourceParts Parts { get; }

    /// <summary>Gets the option that names the directory to write into. It must exist.</summary>
    private protected abstract string RequiredOption { get; }

    /// <summary>Gets the options the command accepts.</summary>
    private protected abstract IReadOnlyList<string> Options { get; }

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
            if (!Options.Contains(arguments[index], StringComparer.Ordinal)
                || !values.TryAdd(arguments[index], arguments[index + 1]))
            {
                error.WriteLine(usage);
                return 1;
            }
        }

        if (!values.TryGetValue(RequiredOption, out var directory) || !Directory.Exists(directory))
        {
            error.WriteLine($"{RequiredOption} must name an existing directory.");
            return 1;
        }

        var options = CreateOptions(arguments[0], values);

        try
        {
            foreach (var path in Generate(options))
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
        WriteNextSteps(options, output);
        return 0;
    }

    /// <summary>Writes the files. The default writes <see cref="Parts"/>.</summary>
    private protected virtual IReadOnlyList<string> Generate(ResourceOptions options) =>
        ResourceGenerator.Generate(options, Parts);

    /// <summary>Writes what the person still has to do by hand.</summary>
    private protected abstract void WriteNextSteps(ResourceOptions options, TextWriter output);

    private static ResourceOptions CreateOptions(string name, Dictionary<string, string> values)
    {
        var project = values.GetValueOrDefault("--project");
        var tests = values.GetValueOrDefault("--tests");
        var testNamespace = values.GetValueOrDefault("--test-namespace") ?? (tests is null ? null : DirectoryName(tests));

        // A command that only writes tests has no application project; the test directory stands in.
        return project is null
            ? new ResourceOptions(name, tests!, testNamespace!, tests, testNamespace)
            : new ResourceOptions(
                name,
                project,
                values.GetValueOrDefault("--namespace") ?? DirectoryName(project),
                tests,
                testNamespace);
    }

    private static string DirectoryName(string path) =>
        new DirectoryInfo(Path.GetFullPath(path)).Name;

    private protected static void WriteContextRegistration(ResourceOptions options, TextWriter output) =>
        output.WriteLine(
            $"  builder.Services.AddProjectNameData<{options.Namespace}.Data.AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));");

    private protected static void WriteMapResource(ResourceOptions options, TextWriter output) =>
        output.WriteLine(
            $"  app.MapResource<{options.Namespace}.Controllers.{options.Name}Controller, {options.Namespace}.Requests.{options.Name}Request>(\"/{ResourceGenerator.RouteFor(options.Name)}\");");
}
