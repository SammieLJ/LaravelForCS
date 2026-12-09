namespace ProjectName.Cli;

/// <summary>Generates a model and its entity configuration.</summary>
public sealed class MakeModelCommand : GeneratorCommand
{
    /// <inheritdoc />
    public override string Name => "make:model";

    /// <inheritdoc />
    public override string Description => "Generates a model and its entity configuration.";

    /// <inheritdoc />
    public override string Usage => "make:model <Name> --project <dir> [--namespace <ns>]";

    private protected override ResourceParts Parts => ResourceParts.Model;

    private protected override string RequiredOption => "--project";

    private protected override IReadOnlyList<string> Options => ["--project", "--namespace"];

    private protected override void WriteNextSteps(ResourceOptions options, TextWriter output)
    {
        output.WriteLine("The configuration registers the model with the context. If the project has no context yet,");
        output.WriteLine("add to Program.cs, before Build() (register the context only once):");
        WriteContextRegistration(options, output);
        output.WriteLine("Then add a migration. See docs/data.md.");
    }
}
