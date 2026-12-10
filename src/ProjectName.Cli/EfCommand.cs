namespace ProjectName.Cli;

/// <summary>Base class of the commands that run <c>dotnet ef</c> for a project.</summary>
/// <remarks>
/// Migrations stay with Entity Framework Core (see ADR 0004). These commands only build the command line,
/// check that <c>dotnet-ef</c> is installed and report its exit code.
/// </remarks>
public abstract class EfCommand : ICommand
{
    /// <summary>The command that installs the tool.</summary>
    internal const string InstallCommand = "dotnet tool install --global dotnet-ef";

    private readonly IProcessRunner _runner;

    private protected EfCommand(IProcessRunner runner) => _runner = runner;

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public abstract string Description { get; }

    /// <inheritdoc />
    public abstract string Usage { get; }

    /// <summary>Gets whether the command takes a migration name as its first argument.</summary>
    private protected virtual bool TakesName => false;

    /// <summary>Builds the arguments after <c>ef</c>.</summary>
    private protected abstract IReadOnlyList<string> EfArguments(string? name);

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        string? name = null;
        string? project = null;
        string? context = null;
        var build = true;
        var index = 0;

        if (TakesName)
        {
            if (arguments.Count == 0 || arguments[0].StartsWith("--", StringComparison.Ordinal))
            {
                return UsageError(error);
            }

            name = arguments[index++];
        }

        for (; index < arguments.Count; index++)
        {
            switch (arguments[index])
            {
                case "--no-build":
                    build = false;
                    break;
                case "--project" when index + 1 < arguments.Count && project is null:
                    project = arguments[++index];
                    break;
                case "--context" when index + 1 < arguments.Count && context is null:
                    context = arguments[++index];
                    break;
                default:
                    return UsageError(error);
            }
        }

        if (project is null)
        {
            return UsageError(error);
        }

        if (name is not null && !MigrationNames.IsValid(name))
        {
            error.WriteLine($"'{name}' is not a usable migration name. Use PascalCase letters and digits, for example CreatePosts.");
            return 1;
        }

        string directory;
        if (Directory.Exists(project))
        {
            directory = Path.GetFullPath(project);
        }
        else if (File.Exists(project))
        {
            directory = Path.GetDirectoryName(Path.GetFullPath(project))!;
        }
        else
        {
            error.WriteLine("--project must name an existing directory or project file.");
            return 1;
        }

        if (_runner.Run("dotnet", ["ef", "--version"], directory, TextWriter.Null, TextWriter.Null) is not 0)
        {
            error.WriteLine("The dotnet-ef tool is not installed. Install it with:");
            error.WriteLine($"  {InstallCommand}");
            error.WriteLine("The project also needs a reference to Microsoft.EntityFrameworkCore.Design. See docs/data.md.");
            return 1;
        }

        // dotnet ef needs restored packages even to read the project. A new project has none yet, so the project
        // is built here (which restores it) and dotnet ef is told not to build it again.
        if (build)
        {
            var built = _runner.Run(
                "dotnet", ["build", Path.GetFullPath(project), "--nologo"], directory, output, error);
            if (built is not 0)
            {
                error.WriteLine("The project could not be built, so dotnet ef was not run.");
                return 1;
            }
        }

        var efArguments = new List<string> { "ef" };
        efArguments.AddRange(EfArguments(name));
        efArguments.Add("--project");
        efArguments.Add(Path.GetFullPath(project));
        if (context is not null)
        {
            efArguments.Add("--context");
            efArguments.Add(context);
        }

        efArguments.Add("--no-build");

        var exitCode = _runner.Run("dotnet", efArguments, directory, output, error);
        if (exitCode is null)
        {
            error.WriteLine("dotnet could not be started.");
            return 1;
        }

        return exitCode.Value == 0 ? 0 : 1;
    }

    private int UsageError(TextWriter error)
    {
        error.WriteLine($"Usage: {Usage}");
        return 1;
    }
}

/// <summary>Validates migration names.</summary>
internal static class MigrationNames
{
    /// <summary>A migration name becomes a class name, so it must be a simple PascalCase identifier.</summary>
    internal static bool IsValid(string name) =>
        name.Length is > 0 and <= 100
        && char.IsAsciiLetterUpper(name[0])
        && name.All(char.IsAsciiLetterOrDigit);
}
