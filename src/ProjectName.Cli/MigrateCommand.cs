namespace ProjectName.Cli;

/// <summary>Applies migrations with <c>dotnet ef database update</c>.</summary>
public sealed class MigrateCommand : EfCommand
{
    /// <summary>Creates the command.</summary>
    public MigrateCommand()
        : this(new ProcessRunner())
    {
    }

    internal MigrateCommand(IProcessRunner runner)
        : base(runner)
    {
    }

    /// <inheritdoc />
    public override string Name => "migrate";

    /// <inheritdoc />
    public override string Description => "Applies pending migrations to the database (runs dotnet ef database update).";

    /// <inheritdoc />
    public override string Usage => "migrate --project <dir|file> [--context <name>] [--no-build]";

    private protected override IReadOnlyList<string> EfArguments(string? name) => ["database", "update"];
}
