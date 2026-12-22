using System.Security.Claims;
using LaraSharp.Cache.Prototypes;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace LaraSharp.Cache.Tests;

public sealed class AppCacheTests
{
    private static ServiceProvider Build(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        return new ServiceCollection().AddLaraSharpCache(configuration).BuildServiceProvider();
    }

    private sealed class Counter
    {
        private int _calls;

        public int Calls => _calls;

        public ValueTask<string> Next(CancellationToken token) => ValueTask.FromResult($"value-{Interlocked.Increment(ref _calls)}");
    }

    [Fact]
    public async Task Remember_runs_the_factory_once_per_key()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();
        var counter = new Counter();

        var first = await cache.RememberAsync("a", counter.Next);
        var second = await cache.RememberAsync("a", counter.Next);
        var other = await cache.RememberAsync("b", counter.Next);

        Assert.Equal("value-1", first);
        Assert.Equal("value-1", second);
        Assert.Equal("value-2", other);
        Assert.Equal(2, counter.Calls);
    }

    [Fact]
    public async Task Concurrent_callers_share_one_factory_run()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();
        var calls = 0;

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => cache.RememberAsync("slow", async token =>
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(100, token);
            return "done";
        }).AsTask()));

        Assert.All(results, result => Assert.Equal("done", result));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Forget_removes_one_entry()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();
        var counter = new Counter();

        await cache.RememberAsync("a", counter.Next);
        await cache.ForgetAsync("a");
        var again = await cache.RememberAsync("a", counter.Next);

        Assert.Equal("value-2", again);
    }

    [Fact]
    public async Task Forget_tag_removes_only_tagged_entries()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();
        var tagged = new Counter();
        var untagged = new Counter();
        var options = new CacheEntryOptions { Tags = ["posts"] };

        await cache.RememberAsync("posts:1", tagged.Next, options);
        await cache.RememberAsync("other", untagged.Next);
        await Task.Delay(50);
        await cache.ForgetTagAsync("posts");
        await Task.Delay(50);

        Assert.Equal("value-2", await cache.RememberAsync("posts:1", tagged.Next, options));
        Assert.Equal("value-1", await cache.RememberAsync("other", untagged.Next));
    }

    [Fact]
    public async Task Entries_expire_after_their_duration()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();
        var counter = new Counter();
        var options = new CacheEntryOptions { Duration = TimeSpan.FromMilliseconds(100) };

        await cache.RememberAsync("short", counter.Next, options);
        await Task.Delay(600);

        Assert.Equal("value-2", await cache.RememberAsync("short", counter.Next, options));
    }

    [Fact]
    public async Task The_key_prefix_is_added_to_keys()
    {
        await using var provider = Build(new() { ["Cache:KeyPrefix"] = "app1:" });
        var cache = provider.GetRequiredService<IAppCache>();
        var hybrid = provider.GetRequiredService<HybridCache>();

        await cache.RememberAsync("k", _ => ValueTask.FromResult("stored"));

        var viaPrefixedKey = await hybrid.GetOrCreateAsync("app1:k", _ => ValueTask.FromResult("not-cached"));
        var viaPlainKey = await hybrid.GetOrCreateAsync("k", _ => ValueTask.FromResult("not-cached"));
        Assert.Equal("stored", viaPrefixedKey);
        Assert.Equal("not-cached", viaPlainKey);
    }

    [Fact]
    public async Task Per_user_keys_keep_callers_apart()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();

        static ClaimsPrincipal User(string id) =>
            new(new ClaimsIdentity([new Claim("sub", id)], authenticationType: "test"));

        var alice = await cache.RememberAsync(CacheKey.ForUser(User("alice"), "profile"), _ => ValueTask.FromResult("alice's data"));
        var bob = await cache.RememberAsync(CacheKey.ForUser(User("bob"), "profile"), _ => ValueTask.FromResult("bob's data"));
        var aliceAgain = await cache.RememberAsync(CacheKey.ForUser(User("alice"), "profile"), _ => ValueTask.FromResult("wrong"));

        Assert.Equal("alice's data", alice);
        Assert.Equal("bob's data", bob);
        Assert.Equal("alice's data", aliceAgain);
    }

    [Fact]
    public void Keys_for_users_and_parts_do_not_collide()
    {
        Assert.NotEqual(CacheKey.Create("a:b", "c"), CacheKey.Create("a", "b:c"));
        Assert.NotEqual(CacheKey.Create("a\\", ":b"), CacheKey.Create("a", "\\:b"));
        Assert.Equal("a:b", CacheKey.Create("a", "b"));

        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.Equal("anonymous:list", CacheKey.ForUser(anonymous, "list"));

        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "u:1")], "test"));
        Assert.Equal("user:u\\:1:list", CacheKey.ForUser(user, "list"));
        Assert.NotEqual(CacheKey.ForUser(anonymous, "list"), CacheKey.ForUser(user, "list"));
    }

    [Fact]
    public void A_signed_in_user_without_an_id_cannot_get_a_key()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", "admin")], "test"));

        Assert.Throws<InvalidOperationException>(() => CacheKey.ForUser(user, "list"));
    }

    [Fact]
    public void Key_parts_are_checked()
    {
        Assert.Throws<ArgumentException>(() => CacheKey.Create());
        Assert.Throws<ArgumentException>(() => CacheKey.Create("a", ""));
        Assert.Throws<ArgumentNullException>(() => CacheKey.ForUser(null!, "x"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("bad\nkey")]
    public async Task Invalid_keys_are_rejected(string key)
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await cache.RememberAsync(key, _ => ValueTask.FromResult(1)));
    }

    [Fact]
    public async Task Too_long_keys_and_bad_tags_are_rejected()
    {
        await using var provider = Build();
        var cache = provider.GetRequiredService<IAppCache>();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await cache.RememberAsync(new string('k', 513), _ => ValueTask.FromResult(1)));
        await Assert.ThrowsAsync<ArgumentException>(async () => await cache.ForgetTagAsync("*"));
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await cache.RememberAsync("k", _ => ValueTask.FromResult(1), new CacheEntryOptions { Tags = ["a,b"] }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            await cache.RememberAsync("k", _ => ValueTask.FromResult(1), new CacheEntryOptions { Duration = TimeSpan.Zero }));
    }

    [Theory]
    [InlineData("Cache:DefaultDurationSeconds", "0")]
    [InlineData("Cache:KeyPrefix", "this-prefix-is-far-too-long-this-prefix-is-far-too-long-this-prefix-is-far-too-long")]
    public async Task Invalid_settings_are_rejected(string key, string value)
    {
        await using var provider = Build(new() { [key] = value });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AppCacheOptions>>().Value);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => CacheExtensions.AddLaraSharpCache(null!, new ConfigurationBuilder().Build()));
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddLaraSharpCache(null!));
    }
}
