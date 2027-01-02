namespace LaraSharp.Cli;

/// <summary>The set of commands the tool knows.</summary>
public sealed class CommandRegistry
{
    private readonly Dictionary<string, ICommand> _commands = new(StringComparer.Ordinal);

    /// <summary>Gets all commands ordered by name.</summary>
    public IReadOnlyList<ICommand> Commands =>
        _commands.Values.OrderBy(command => command.Name, StringComparer.Ordinal).ToArray();

    /// <summary>Creates a registry with the built-in commands.</summary>
    public static CommandRegistry CreateDefault()
    {
        var registry = new CommandRegistry();
        registry.Register(new ListCommand(registry));
        registry.Register(new MakeResourceCommand());
        registry.Register(new MakeModelCommand());
        registry.Register(new MakeRequestCommand());
        registry.Register(new MakeControllerCommand());
        registry.Register(new MakeTestCommand());
        registry.Register(new RouteListCommand());
        registry.Register(new QueueFailedCommand());
        registry.Register(new QueueRetryCommand());
        registry.Register(new MakeMigrationCommand());
        registry.Register(new MigrateCommand());
        registry.Register(new NewCommand());
        return registry;
    }

    /// <summary>Adds a command.</summary>
    /// <exception cref="ArgumentException">The name is empty or already registered.</exception>
    public void Register(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);

        if (!_commands.TryAdd(command.Name, command))
        {
            throw new ArgumentException($"A command named '{command.Name}' is already registered.", nameof(command));
        }
    }

    /// <summary>Finds a command by its exact name.</summary>
    public ICommand? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _commands.GetValueOrDefault(name);
    }

    /// <summary>Returns the names of commands that look like a mistyped <paramref name="name"/>.</summary>
    public IReadOnlyList<string> Suggest(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _commands.Keys
            .Select(candidate => (Name: candidate, Distance: Distance(name, candidate)))
            .Where(match => match.Name.StartsWith(name, StringComparison.Ordinal) || match.Distance <= 2)
            .OrderBy(match => match.Distance)
            .ThenBy(match => match.Name, StringComparer.Ordinal)
            .Select(match => match.Name)
            .ToArray();
    }

    private static int Distance(string left, string right)
    {
        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];
        for (var column = 0; column <= right.Length; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= left.Length; row++)
        {
            current[0] = row;
            for (var column = 1; column <= right.Length; column++)
            {
                var cost = left[row - 1] == right[column - 1] ? 0 : 1;
                current[column] = Math.Min(
                    Math.Min(current[column - 1] + 1, previous[column] + 1),
                    previous[column - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }
}
