using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blog.Data;
using Blog.Events;
using Blog.Models;
using LaraSharp.Events;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Blog.Tests;

// Written by hand: authorization, the cached list and the event (Sprint 5, APP-08).
public sealed class ApplicationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly List<int> _changed = [];
    private readonly WebApplicationFactory<Program> _factory;

    public ApplicationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_database};Pooling=False");
            builder.UseSetting("Database:EnsureCreated", "true");
            builder.UseSetting("Authentication:Jwt:Authority", "");
            builder.UseSetting("Authentication:Jwt:Issuer", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:Audience", TestToken.Issuer);
            builder.UseSetting("Authentication:Jwt:SigningKey", TestToken.Key);
            builder.ConfigureTestServices(services => services
                .AddSingleton(_changed)
                .AddListener<PostChanged, Recorder>());
        });
    }

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_database);
    }

    private sealed class Recorder(List<int> changed) : IEventListener<PostChanged>
    {
        public Task HandleAsync(PostChanged @event, CancellationToken cancellationToken)
        {
            changed.Add(@event.PostId);
            return Task.CompletedTask;
        }
    }

    public static TheoryData<string, string> ProtectedRoutes()
    {
        var routes = new TheoryData<string, string>();
        foreach (var resource in new[] { "posts", "categories" })
        {
            routes.Add("GET", $"/{resource}");
            routes.Add("GET", $"/{resource}/1");
            routes.Add("POST", $"/{resource}");
            routes.Add("PUT", $"/{resource}/1");
            routes.Add("DELETE", $"/{resource}/1");
        }

        return routes;
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Resource_routes_need_a_user_with_the_permission(string method, string path)
    {
        using var anonymous = _factory.CreateClient();
        using var unauthorized = await SendAsync(anonymous, method, path);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal("application/problem+json", unauthorized.Content.Headers.ContentType?.MediaType);

        using var other = TestToken.SignIn(_factory.CreateClient(), "something-else");
        using var forbidden = await SendAsync(other, method, path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task A_permission_opens_only_its_own_resource()
    {
        using var client = TestToken.SignIn(_factory.CreateClient(), "posts");

        using var posts = await client.GetAsync("/posts");
        using var categories = await client.GetAsync("/categories");

        Assert.Equal(HttpStatusCode.OK, posts.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, categories.StatusCode);
    }

    [Fact]
    public async Task The_start_page_is_open()
    {
        using var client = _factory.CreateClient();

        Assert.Equal("Hello from Blog!", await client.GetStringAsync("/"));
    }

    [Fact]
    public async Task The_list_is_cached_until_a_post_changes()
    {
        using var client = TestToken.SignIn(_factory.CreateClient(), "posts");
        using var first = await client.PostAsJsonAsync("/posts", new { name = "First" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(1, await CountAsync(client));

        // Written directly to the database, so no event is raised and the cached list is still served.
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(new Post { Name = "Behind the cache" });
            await db.SaveChangesAsync();
        }

        Assert.Equal(1, await CountAsync(client));

        using var second = await client.PostAsJsonAsync("/posts", new { name = "Second" });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(3, await CountAsync(client));
    }

    [Fact]
    public async Task Creating_updating_and_deleting_raise_the_event()
    {
        using var client = TestToken.SignIn(_factory.CreateClient(), "posts");

        using var created = await client.PostAsJsonAsync("/posts", new { name = "First" });
        var location = created.Headers.Location;
        using var updated = await client.PutAsJsonAsync(location, new { name = "Second" });
        using var deleted = await client.DeleteAsync(location);
        using var missing = await client.DeleteAsync(location);

        Assert.Equal(3, _changed.Count);
        Assert.Single(_changed.Distinct());
    }

    private static async Task<int> CountAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/posts")).GetArrayLength();

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { name = "x" });
        }

        return client.SendAsync(request);
    }
}
