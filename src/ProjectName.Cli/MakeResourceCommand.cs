namespace ProjectName.Cli;

/// <summary>Generates the files of a database-backed resource.</summary>
public sealed class MakeResourceCommand : GeneratorCommand
{
    /// <inheritdoc />
    public override string Name => "make:resource";

    /// <inheritdoc />
    public override string Description => "Generates a model, request, controller and configuration for a resource.";

    /// <inheritdoc />
    public override string Usage =>
        "make:resource <Name> --project <dir> [--namespace <ns>] [--tests <dir>] [--test-namespace <ns>]";

    private protected override ResourceParts Parts => ResourceParts.All;

    private protected override string RequiredOption => "--project";

    private protected override IReadOnlyList<string> Options =>
        ["--project", "--namespace", "--tests", "--test-namespace"];

    // The test is only written when a test directory is given.
    private protected override IReadOnlyList<string> Generate(ResourceOptions options) =>
        ResourceGenerator.Generate(options);

    private protected override void WriteNextSteps(ResourceOptions options, TextWriter output)
    {
        output.WriteLine("Add to Program.cs, before Build() (register the context only once):");
        WriteContextRegistration(options, output);
        output.WriteLine($"  builder.Services.AddScoped<{options.Namespace}.Controllers.{options.Name}Controller>();");
        output.WriteLine("After Build():");
        WriteMapResource(options, output);
        output.WriteLine("Then add a migration. See docs/data.md.");
    }
}
