using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ProjectName.Data.Tests;

public sealed class Note
{
    public int Id { get; set; }

    public required string Title { get; set; }
}

public sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder) => builder.HasIndex(note => note.Title).IsUnique();
}

public sealed class NotesContext(DbContextOptions<NotesContext> options) : ConventionDbContext(options)
{
    public DbSet<Note> Notes => Set<Note>();
}

/// <summary>A new, empty database that is deleted on disposal.</summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public const string PostgresVariable = "PROJECTNAME_TEST_POSTGRES";

    private readonly ServiceProvider _services;

    private TestDatabase(ServiceProvider services) => _services = services;

    public static async Task<TestDatabase> CreateAsync(string provider)
    {
        var name = $"pn_{Guid.NewGuid():N}";
        var connectionString = provider == "postgres"
            ? new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(PostgresVariable))
            {
                Database = name,
                Pooling = false,
            }.ConnectionString
            : $"Data Source={Path.Combine(Path.GetTempPath(), name)}.db;Pooling=False";

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connectionString })
            .Build();

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddProjectNameData<NotesContext>((options, value) =>
            {
                if (provider == "postgres")
                {
                    options.UseNpgsql(value);
                }
                else
                {
                    options.UseSqlite(value);
                }
            })
            .BuildServiceProvider();

        var database = new TestDatabase(services);
        await database.UseAsync(context => context.Database.EnsureCreatedAsync());
        return database;
    }

    /// <summary>Runs an action with a fresh context.</summary>
    public async Task UseAsync(Func<NotesContext, Task> action)
    {
        await using var scope = _services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<NotesContext>());
    }

    public async ValueTask DisposeAsync()
    {
        await UseAsync(context => context.Database.EnsureDeletedAsync());
        await _services.DisposeAsync();
    }
}
