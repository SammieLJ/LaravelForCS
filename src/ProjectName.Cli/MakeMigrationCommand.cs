namespace ProjectName.Cli;

/// <summary>Adds a migration with <c>dotnet ef migrations add</c>.</summary>
public sealed class MakeMigrationCommand : EfCommand
{
    /// <summary>Creates the command.</summary>
    public MakeMigrationCommand()
        : this(new ProcessRunner())
    {
    }

    internal MakeMigrationCommand(IProcessRunner runner)
        : base(runner)
    {
    }

    /// <inheritdoc />
    public override string Name => "make:migration";

    /// <inheritdoc />
    public override string Description => "Adds an Entity Framework Core migration (runs dotnet ef migrations add).";

    /// <inheritdoc />
    public override string Usage => "make:migration <Name> --project <dir|file> [--context <name>] [--no-build]";

    private protected override bool TakesName => true;

    private protected override IReadOnlyList<string> EfArguments(string? name) => ["migrations", "add", name!];
}
