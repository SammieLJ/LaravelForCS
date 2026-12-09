namespace ProjectName.Cli;

/// <summary>Generates a form request.</summary>
public sealed class MakeRequestCommand : GeneratorCommand
{
    /// <inheritdoc />
    public override string Name => "make:request";

    /// <inheritdoc />
    public override string Description => "Generates a form request with validation rules.";

    /// <inheritdoc />
    public override string Usage => "make:request <Name> --project <dir> [--namespace <ns>]";

    private protected override ResourceParts Parts => ResourceParts.Request;

    private protected override string RequiredOption => "--project";

    private protected override IReadOnlyList<string> Options => ["--project", "--namespace"];

    private protected override void WriteNextSteps(ResourceOptions options, TextWriter output)
    {
        output.WriteLine("Use it as the request type of a resource, for example:");
        output.WriteLine(
            $"  app.MapResource<YourController, {options.Namespace}.Requests.{options.Name}Request>(\"/{ResourceGenerator.RouteFor(options.Name)}\");");
    }
}
