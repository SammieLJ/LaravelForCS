namespace ProjectName.Cli;

/// <summary>Command-line entry point.</summary>
public static class CliApplication
{
    /// <summary>The name of the installed tool, as typed in a shell.</summary>
    public const string ToolName = "projectname";

    /// <summary>Runs the process.</summary>
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>Runs a command with the built-in commands and returns the exit code.</summary>
    public static int Run(string[] args, TextWriter output, TextWriter error) =>
        Run(args, CommandRegistry.CreateDefault(), output, error);

    /// <summary>Runs a command from <paramref name="registry"/> and returns the exit code.</summary>
    /// <remarks>
    /// No arguments lists the commands. <c>help [command]</c> and <c>&lt;command&gt; --help</c> show usage.
    /// An unknown command exits with 1 and suggests similar names.
    /// </remarks>
    public static int Run(string[] args, CommandRegistry registry, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            return RunList(registry, output, error);
        }

        if (args[0] == "help")
        {
            return args.Length == 1
                ? RunList(registry, output, error)
                : Help(registry, args[1], output, error);
        }

        var command = registry.Find(args[0]);
        if (command is null)
        {
            return Unknown(registry, args[0], error);
        }

        if (args.Length > 1 && args[1] is "--help" or "-h")
        {
            WriteHelp(command, output);
            return 0;
        }

        return command.Run(args[1..], output, error);
    }

    private static int RunList(CommandRegistry registry, TextWriter output, TextWriter error) =>
        (registry.Find("list") ?? new ListCommand(registry)).Run([], output, error);

    private static int Help(CommandRegistry registry, string name, TextWriter output, TextWriter error)
    {
        var command = registry.Find(name);
        if (command is null)
        {
            return Unknown(registry, name, error);
        }

        WriteHelp(command, output);
        return 0;
    }

    private static void WriteHelp(ICommand command, TextWriter output)
    {
        output.WriteLine(command.Description);
        output.WriteLine();
        output.WriteLine($"Usage: {ToolName} {command.Usage}");
    }

    private static int Unknown(CommandRegistry registry, string name, TextWriter error)
    {
        error.WriteLine($"Command '{name}' is not defined.");

        var suggestions = registry.Suggest(name);
        if (suggestions.Count > 0)
        {
            error.WriteLine();
            error.WriteLine("Did you mean one of these?");
            foreach (var suggestion in suggestions)
            {
                error.WriteLine($"  {suggestion}");
            }
        }

        error.WriteLine();
        error.WriteLine($"Run '{ToolName} list' to see the available commands.");
        return 1;
    }
}
