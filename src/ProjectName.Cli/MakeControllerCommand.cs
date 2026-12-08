namespace ProjectName.Cli;

/// <summary>Generates a resource controller.</summary>
public sealed class MakeControllerCommand : GeneratorCommand
{
    /// <inheritdoc />
    public override string Name => "make:controller";

    /// <inheritdoc />
    public override string Description => "Generates a resource controller.";

    /// <inheritdoc />
    public override string Usage => "make:controller <Name> --project <dir> [--namespace <ns>]";

    private protected override ResourceParts Parts => ResourceParts.Controller;

    private protected override string RequiredOption => "--project";

    private protected override IReadOnlyList<string> Options => ["--project", "--namespace"];

    private protected override void WriteNextSteps(ResourceOptions options, TextWriter output)
    {
        output.WriteLine(
            $"It expects {options.Namespace}.Models.{options.Name} and {options.Namespace}.Requests.{options.Name}Request.");
        output.WriteLine("Create them with make:model and make:request if they do not exist.");
        output.WriteLine("Add to Program.cs, before Build() (register the context only once):");
        WriteContextRegistration(options, output);
        output.WriteLine($"  builder.Services.AddScoped<{options.Namespace}.Controllers.{options.Name}Controller>();");
        output.WriteLine("After Build():");
        WriteMapResource(options, output);
    }
}
