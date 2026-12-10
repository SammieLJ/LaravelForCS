using System.Text;
using Xunit;

namespace ProjectName.Cli.Tests;

// docs/cli-reference.md is generated from the command definitions, so it cannot drift from `list` and `--help`.
// To update it after changing a command, run the tests once with PROJECTNAME_UPDATE_DOCS=1 and commit the file.
public sealed class CliReferenceTests
{
    private const string UpdateVariable = "PROJECTNAME_UPDATE_DOCS";

    [Fact]
    public void TheReferenceMatchesTheCommands()
    {
        var expected = Generate(CommandRegistry.CreateDefault());
        var path = Path.Combine(RepositoryRoot(), "docs", "cli-reference.md");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, expected);
            return;
        }

        Assert.True(File.Exists(path), $"{path} is missing. Run the tests with {UpdateVariable}=1 to create it.");
        Assert.True(
            expected == File.ReadAllText(path).ReplaceLineEndings("\n"),
            $"docs/cli-reference.md is out of date. Run the tests with {UpdateVariable}=1 and commit the result.");
    }

    [Fact]
    public void EveryCommandHasADescriptionAndUsage()
    {
        foreach (var command in CommandRegistry.CreateDefault().Commands)
        {
            Assert.False(string.IsNullOrWhiteSpace(command.Description), command.Name);
            Assert.StartsWith(command.Name, command.Usage, StringComparison.Ordinal);
        }
    }

    private static string Generate(CommandRegistry registry)
    {
        var text = new StringBuilder();
        text.Append("# CLI reference\n\n");
        text.Append($"<!-- Generated from the command definitions by CliReferenceTests. To update it, run the tests with {UpdateVariable}=1. -->\n\n");
        text.Append("Run `projectname list` for the commands and `projectname <command> --help` for one command. ");
        text.Append("This page lists the same text. See [the CLI page](cli.md) for how the commands behave and ");
        text.Append("[getting started](getting-started.md) for a walkthrough.\n\n");

        foreach (var command in registry.Commands)
        {
            text.Append($"## `{command.Name}`\n\n{command.Description}\n\n```text\n{CliApplication.ToolName} {command.Usage}\n```\n\n");
        }

        return text.ToString().TrimEnd('\n') + "\n";
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ProjectName.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
