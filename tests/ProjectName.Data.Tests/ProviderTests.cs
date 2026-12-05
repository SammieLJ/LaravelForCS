using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProjectName.Data.Prototypes;
using Xunit;

namespace ProjectName.Data.Tests;

public sealed class ProviderTests
{
    // SQLite always runs. PostgreSQL runs when a server connection string is provided, as in CI.
    public static TheoryData<string> Providers
    {
        get
        {
            var providers = new TheoryData<string> { "sqlite" };
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(TestDatabase.PostgresVariable)))
            {
                providers.Add("postgres");
            }

            return providers;
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task ModelSet_CreatesFindsAndDeletes(string provider)
    {
        await using var database = await TestDatabase.CreateAsync(provider);
        var id = 0;

        await database.UseAsync(async context =>
            id = (await new ModelSet<Note>(context).CreateAsync(new Note { Title = "a" })).Id);

        await database.UseAsync(async context =>
        {
            var notes = new ModelSet<Note>(context);
            Assert.Equal("a", (await notes.FindAsync(id))?.Title);
            Assert.True(await notes.DeleteAsync(id));
            Assert.False(await notes.DeleteAsync(id));
        });
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Paginate_ReturnsRequestedPage(string provider)
    {
        await using var database = await TestDatabase.CreateAsync(provider);
        await database.UseAsync(async context =>
        {
            context.AddRange(new[] { "c", "a", "b" }.Select(title => new Note { Title = title }));
            await context.SaveChangesAsync();
        });

        await database.UseAsync(async context =>
        {
            var page = await context.Notes.OrderBy(note => note.Title).PaginateAsync(2, 2);

            Assert.Equal(3, page.Total);
            Assert.Equal("c", Assert.Single(page.Items).Title);
        });
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Configuration_IsAppliedFromTheContextAssembly(string provider)
    {
        await using var database = await TestDatabase.CreateAsync(provider);

        await database.UseAsync(async context =>
        {
            context.AddRange(new Note { Title = "same" }, new Note { Title = "same" });

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        });
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Transaction_CanBeRolledBack(string provider)
    {
        await using var database = await TestDatabase.CreateAsync(provider);

        await database.UseAsync(async context =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            context.Add(new Note { Title = "temporary" });
            await context.SaveChangesAsync();
            await transaction.RollbackAsync();
        });

        await database.UseAsync(async context => Assert.False(await context.Notes.AnyAsync()));
    }

    [Fact]
    public void MissingConnectionString_FailsWithItsName()
    {
        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddProjectNameData<NotesContext>((options, value) => options.UseSqlite(value), "Reports")
            .BuildServiceProvider();
        using var scope = services.CreateScope();

        var exception = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<NotesContext>());

        Assert.Contains("Reports", exception.Message);
    }
}
