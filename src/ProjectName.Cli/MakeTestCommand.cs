namespace ProjectName.Cli;

/// <summary>Generates integration tests for a resource.</summary>
public sealed class MakeTestCommand : GeneratorCommand
{
    /// <inheritdoc />
    public override string Name => "make:test";

    /// <inheritdoc />
    public override string Description => "Generates integration tests for a resource.";

    /// <inheritdoc />
    public override string Usage => "make:test <Name> --tests <dir> [--test-namespace <ns>]";

    private protected override ResourceParts Parts => ResourceParts.Test;

    private protected override string RequiredOption => "--tests";

    private protected override IReadOnlyList<string> Options => ["--tests", "--test-namespace"];

    private protected override void WriteNextSteps(ResourceOptions options, TextWriter output)
    {
        output.WriteLine(
            $"The tests expect the resource at /{ResourceGenerator.RouteFor(options.Name)} and the application's Program class to be visible to the test project.");
        output.WriteLine("They need a reference to the application and Microsoft.AspNetCore.Mvc.Testing.");
    }
}
