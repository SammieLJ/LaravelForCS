namespace ProjectName.Cli;

/// <summary>Command-line entry point.</summary>
public static class CliApplication
{
    private const string Usage =
        "Usage: make:resource <Name> --project <dir> [--namespace <ns>] [--tests <dir>] [--test-namespace <ns>]";

    /// <summary>Runs the process.</summary>
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>Runs a command and returns the exit code.</summary>
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length < 2 || args[0] != "make:resource" || args.Length % 2 != 0)
        {
            error.WriteLine(Usage);
            return 1;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 2; index < args.Length; index += 2)
        {
            if (args[index] is not ("--project" or "--namespace" or "--tests" or "--test-namespace")
                || !values.TryAdd(args[index], args[index + 1]))
            {
                error.WriteLine(Usage);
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
            args[1],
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
