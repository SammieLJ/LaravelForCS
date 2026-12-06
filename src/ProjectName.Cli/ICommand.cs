namespace ProjectName.Cli;

/// <summary>A command that can be run from the command line.</summary>
public interface ICommand
{
    /// <summary>Gets the name typed by the user, for example <c>make:resource</c>.</summary>
    string Name { get; }

    /// <summary>Gets a one-line description shown by <c>list</c>.</summary>
    string Description { get; }

    /// <summary>Gets the usage line shown by <c>--help</c>, without the tool name.</summary>
    string Usage { get; }

    /// <summary>Runs the command.</summary>
    /// <param name="arguments">The arguments after the command name.</param>
    /// <param name="output">Receives normal output.</param>
    /// <param name="error">Receives error messages.</param>
    /// <returns>The process exit code. Zero means success.</returns>
    int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error);
}
