namespace ProjectName.Cli;

/// <summary>Lists the available commands.</summary>
public sealed class ListCommand(CommandRegistry registry) : ICommand
{
    /// <inheritdoc />
    public string Name => "list";

    /// <inheritdoc />
    public string Description => "Lists the available commands.";

    /// <inheritdoc />
    public string Usage => "list";

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (arguments.Count > 0)
        {
            error.WriteLine($"Usage: {CliApplication.ToolName} {Usage}");
            return 1;
        }

        var commands = registry.Commands;
        var width = commands.Select(command => command.Name.Length).DefaultIfEmpty(0).Max();

        output.WriteLine($"Usage: {CliApplication.ToolName} <command> [options]");
        output.WriteLine();
        output.WriteLine("Available commands:");
        foreach (var command in commands)
        {
            output.WriteLine($"  {command.Name.PadRight(width)}  {command.Description}");
        }

        output.WriteLine();
        output.WriteLine($"Run '{CliApplication.ToolName} <command> --help' for details.");
        return 0;
    }
}
