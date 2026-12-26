using System.Text.Json;
using System.Net.Http.Json;
using Blog.Controllers;
using Blog.Data;
using Blog.Requests;
using LaraSharp.Cache.Prototypes;
using LaraSharp.Events;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Blog.Tests;

// Written by hand: a request that is cancelled after its change was saved still drops the cached list (APP-09).
public sealed class CancellationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;

    public CancellationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False");
            builder.UseSetting("Database:EnsureCreated", "true");
            builder.UseSetting("Authentication:Jwt:Authority", "");
            builder.UseSetting("Authentication:Jwt:Issuer", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:Audience", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:SigningKey", TestToken.Key);
        });
    }

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_database);
    }

    private sealed class CancelAfterSave(CancellationTokenSource source) : SaveChangesInterceptor
    {
        public override ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            source.Cancel();
            return ValueTask.FromResult(result);
        }
    }

    [Fact]
    public async Task The_cached_list_is_dropped_even_when_the_request_is_cancelled_after_saving()
    {
        using var client = TestToken.SignIn(_factory.CreateClient(), "posts");
        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>("/posts")).GetArrayLength());

        using var source = new CancellationTokenSource();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_database};Pooling=False")
            .AddInterceptors(new CancelAfterSave(source))
            .Options;
        await using (var db = new AppDbContext(options))
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var controller = new PostController(
                db,
                scope.ServiceProvider.GetRequiredService<IAppCache>(),
                scope.ServiceProvider.GetRequiredService<IEventDispatcher>());

            await controller.Store(new PostRequest { Name = "Saved" }, source.Token);
        }

        Assert.True(source.IsCancellationRequested);
        Assert.Equal(1, (await client.GetFromJsonAsync<JsonElement>("/posts")).GetArrayLength());
    }
}
