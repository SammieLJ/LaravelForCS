using System.Text.Json;
using LaraSharp.Queue.Prototypes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed class JobContractTests
{
    public sealed record Greet(int UserId, string Name);

    public sealed record Other(int Id);

    public record Base(int Id);

    public sealed record Derived(int Id) : Base(Id);

    public sealed record Surprise(string TypeName, object? Value);

    public sealed class Log
    {
        public List<(object Job, object Handler)> Runs { get; } = [];
    }

    public sealed class GreetHandler(Log log) : IJobHandler<Greet>
    {
        public Task HandleAsync(Greet job, CancellationToken cancellationToken)
        {
            log.Runs.Add((job, this));
            return Task.CompletedTask;
        }
    }

    public sealed class OtherHandler : IJobHandler<Other>
    {
        public Task HandleAsync(Other job, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public sealed class BaseHandler : IJobHandler<Base>
    {
        public Task HandleAsync(Base job, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public sealed class SurpriseHandler : IJobHandler<Surprise>
    {
        public Task HandleAsync(Surprise job, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static ServiceProvider Build(Action<IServiceCollection>? more = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<Log>();
        services.AddJob<Greet, GreetHandler>("greet");
        more?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    [Fact]
    public async Task A_saved_job_runs_with_the_same_data()
    {
        await using var provider = Build();
        var (name, payload) = provider.GetRequiredService<JobSerializer>().Serialize(new Greet(7, "Ana"));

        await provider.GetRequiredService<JobRunner>().RunAsync(name, payload, CancellationToken.None);

        Assert.Equal("greet", name);
        Assert.Equal(new Greet(7, "Ana"), Assert.Single(provider.GetRequiredService<Log>().Runs).Job);
    }

    [Fact]
    public async Task Every_run_has_its_own_scope()
    {
        await using var provider = Build();
        var runner = provider.GetRequiredService<JobRunner>();

        await runner.RunAsync("greet", """{"userId":1,"name":"a"}""", CancellationToken.None);
        await runner.RunAsync("greet", """{"userId":1,"name":"a"}""", CancellationToken.None);

        var runs = provider.GetRequiredService<Log>().Runs;
        Assert.NotSame(runs[0].Handler, runs[1].Handler);
    }

    [Theory]
    [InlineData("unknown", """{"userId":1,"name":"a"}""")]
    [InlineData("System.Diagnostics.Process", "{}")]
    [InlineData("Greet", """{"userId":1,"name":"a"}""")]
    [InlineData("greet", "not json")]
    [InlineData("greet", "null")]
    [InlineData("greet", "{}")]
    [InlineData("greet", """{"userId":1}""")]
    [InlineData("greet", """{"userId":1,"name":null}""")]
    [InlineData("greet", """{"userId":"many","name":"a"}""")]
    public async Task A_payload_that_cannot_be_read_fails(string name, string payload)
    {
        await using var provider = Build();

        await Assert.ThrowsAsync<JobPayloadException>(
            () => provider.GetRequiredService<JobRunner>().RunAsync(name, payload, CancellationToken.None));

        Assert.Empty(provider.GetRequiredService<Log>().Runs);
    }

    [Fact]
    public async Task The_error_does_not_repeat_the_data()
    {
        await using var provider = Build();

        var error = Assert.Throws<JobPayloadException>(() => provider.GetRequiredService<JobSerializer>()
            .Deserialize("greet", """{"userId":"private-value","name":"a"}"""));

        Assert.DoesNotContain("private-value", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Type_names_inside_the_data_are_only_text()
    {
        using var provider = Build(services => services.AddJob<Surprise, SurpriseHandler>("surprise"));

        var (_, job) = provider.GetRequiredService<JobSerializer>().Deserialize(
            "surprise",
            """{"typeName":"System.Uri","value":{"$type":"System.Uri","x":1}}""");

        Assert.IsType<JsonElement>(Assert.IsType<Surprise>(job).Value);
    }

    [Fact]
    public void Data_over_the_limit_is_refused_when_saving_and_when_reading()
    {
        using var provider = Build(services => services.Configure<QueueOptions>(o => o.MaxPayloadBytes = 40));
        var serializer = provider.GetRequiredService<JobSerializer>();
        var name = new string('č', 20); // two bytes each

        Assert.Throws<JobPayloadException>(() => serializer.Serialize(new Greet(1, name)));
        Assert.Throws<JobPayloadException>(
            () => serializer.Deserialize("greet", $$"""{"userId":1,"name":"{{name}}"}"""));
    }

    [Fact]
    public void A_limit_of_zero_is_refused()
    {
        using var provider = Build(services => services.Configure<QueueOptions>(o => o.MaxPayloadBytes = 0));

        Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<QueueOptions>>().Value);
    }

    [Fact]
    public void An_unregistered_job_cannot_be_saved()
    {
        using var provider = Build(services => services.AddJob<Base, BaseHandler>("base"));
        var serializer = provider.GetRequiredService<JobSerializer>();

        Assert.Throws<InvalidOperationException>(() => serializer.Serialize(new Other(1)));
        Assert.Throws<InvalidOperationException>(() => serializer.Serialize(new Derived(1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Greet")]
    [InlineData("-greet")]
    [InlineData("send mail")]
    [InlineData("greet\n")]
    public void A_bad_name_is_refused(string name) =>
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddJob<Other, OtherHandler>(name));

    [Fact]
    public void A_name_is_at_most_100_characters()
    {
        new ServiceCollection().AddJob<Other, OtherHandler>(new string('a', 100));

        Assert.Throws<ArgumentException>(
            () => new ServiceCollection().AddJob<Other, OtherHandler>(new string('a', 101)));
    }

    [Fact]
    public void A_name_and_a_job_type_are_used_once()
    {
        var services = new ServiceCollection();
        services.AddJob<Greet, GreetHandler>("greet");
        services.AddJob<Greet, GreetHandler>("greet");

        Assert.Throws<InvalidOperationException>(() => services.AddJob<Other, OtherHandler>("greet"));
        Assert.Throws<InvalidOperationException>(() => services.AddJob<Greet, GreetHandler>("greet-again"));
        Assert.Single(services, descriptor => descriptor.ImplementationInstance is JobRegistration);
    }
}
