using Xunit;

namespace LaraSharp.Cli.Tests;

public sealed class QueueCommandTests : IDisposable
{
    private const string Failed = """
        {
          "error": null, "retried": 0, "total": 1,
          "jobs": [ { "id": 7, "name": "send-mail", "attempts": 3, "failedAt": "2027-01-02T10:00:00+00:00",
                      "errorType": "System.TimeoutException", "errorMessage": "too\\u001b[31m\\nslow" } ]
        }
        """;

    private const string Retried = """{ "error": null, "retried": 2, "total": 0, "jobs": [] }""";

    private readonly string _project = Directory.CreateTempSubdirectory("queue-").FullName;

    public void Dispose() => Directory.Delete(_project, recursive: true);

    [Fact]
    public void ListsFailedJobsWithoutControlCharacters()
    {
        var launcher = new FakeLauncher(Failed);

        var (exitCode, output, error) = Run(new QueueFailedCommand(launcher), "--project", _project);

        Assert.Equal(0, exitCode);
        Assert.Empty(error);
        Assert.Contains("send-mail", output, StringComparison.Ordinal);
        Assert.Contains("2027-01-02 10:00:00", output, StringComparison.Ordinal);
        Assert.Contains("TimeoutException: too [31m slow", output, StringComparison.Ordinal);
        Assert.DoesNotContain('\u001b', output);
        Assert.Equal("failed", launcher.Variables["LaraSharp__QueueCommand"]);
        Assert.False(File.Exists(launcher.Variables["LaraSharp__QueueCommandFile"]));
        Assert.False(launcher.Variables.ContainsKey("ASPNETCORE_ENVIRONMENT"));
    }

    [Theory]
    [InlineData("all")]
    [InlineData("12")]
    public void AsksForARetry(string which)
    {
        var launcher = new FakeLauncher(Retried);

        var (exitCode, output, _) = Run(
            new QueueRetryCommand(launcher), which, "--project", _project, "--environment", "Development");

        Assert.Equal(0, exitCode);
        Assert.Contains("put back in the queue: 2.", output, StringComparison.Ordinal);
        Assert.Equal($"retry:{which}", launcher.Variables["LaraSharp__QueueCommand"]);
        Assert.Equal("Development", launcher.Variables["ASPNETCORE_ENVIRONMENT"]);
    }

    [Theory]
    [InlineData("--project x")]
    [InlineData("zero --project x")]
    [InlineData("0 --project x")]
    [InlineData("-1 --project x")]
    [InlineData("1 2 --project x")]
    [InlineData("all")]
    [InlineData("all --json --project x")]
    public void RejectsBadRetryArguments(string commandLine)
    {
        var launcher = new FakeLauncher(Retried);

        var (exitCode, _, error) = Run(new QueueRetryCommand(launcher), commandLine.Split(' '));

        Assert.Equal(1, exitCode);
        Assert.Empty(launcher.Variables);
        Assert.Contains("queue:retry <id|all>", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportsTheApplicationsError()
    {
        var launcher = new FakeLauncher(
            """{ "error": "No failed job has the id 9.", "retried": 0, "total": 0, "jobs": [] }""");

        var (exitCode, output, error) = Run(new QueueRetryCommand(launcher), "9", "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.Contains("No failed job has the id 9.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportsAnApplicationWithoutAQueue()
    {
        var launcher = new FakeLauncher(answer: null);

        var (exitCode, _, error) = Run(new QueueFailedCommand(launcher), "--project", _project);

        Assert.Equal(1, exitCode);
        Assert.Contains("AddLaraSharpQueue", error, StringComparison.Ordinal);
    }

    private static (int ExitCode, string Output, string Error) Run(ICommand command, params string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = command.Run(arguments, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class FakeLauncher(string? answer) : IAppLauncher
    {
        public Dictionary<string, string> Variables { get; } = [];

        public AppRun Run(string project, bool build, IReadOnlyDictionary<string, string> variables, TimeSpan timeout)
        {
            foreach (var (name, value) in variables)
            {
                Variables[name] = value;
            }

            if (answer is not null)
            {
                File.WriteAllText(variables["LaraSharp__QueueCommandFile"], answer);
            }

            return new AppRun(0, string.Empty);
        }
    }
}
