using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using LaraSharp.Cache.Prototypes;
using LaraSharp.Events;
using LaraSharp.Routing;
using Blog.Data;
using Blog.Events;
using Blog.Models;
using Blog.Requests;

namespace Blog.Controllers;

public sealed class PostController(AppDbContext db, IAppCache cache, IEventDispatcher events)
    : IResourceController<PostRequest>
{
    // Returns at most 100 items. Add paging before relying on larger lists.
    // Every permitted caller gets the same list, so the cache key does not contain the caller. If the list ever
    // depends on who asks, build the key with CacheKey.ForUser.
    public async Task<IResult> Index(CancellationToken cancellationToken) =>
        Results.Ok(await cache.RememberAsync(
            "posts:index",
            async token => await db.Set<Post>()
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Take(100)
                .ToListAsync(token),
            new CacheEntryOptions { Duration = TimeSpan.FromSeconds(30), Tags = [ForgetCachedPosts.Tag] },
            cancellationToken));

    public async Task<IResult> Show(int id, CancellationToken cancellationToken) =>
        await FindAsync(id, cancellationToken) is { } item ? Results.Ok(item) : Results.NotFound();

    public async Task<IResult> Store(PostRequest input, CancellationToken cancellationToken)
    {
        var item = new Post { Name = input.Name };
        db.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        await RaiseChangedAsync(item.Id);
        return Results.CreatedAtRoute("posts.show", new { id = item.Id }, item);
    }

    public async Task<IResult> Update(int id, PostRequest input, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } item)
        {
            return Results.NotFound();
        }

        item.Name = input.Name;
        await db.SaveChangesAsync(cancellationToken);
        await RaiseChangedAsync(item.Id);
        return Results.Ok(item);
    }

    public async Task<IResult> Destroy(int id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } item)
        {
            return Results.NotFound();
        }

        db.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        await RaiseChangedAsync(item.Id);
        return Results.NoContent();
    }

    // The change is already saved, so a client that goes away must not stop the listeners.
    private Task RaiseChangedAsync(int id) => events.DispatchAsync(new PostChanged(id), CancellationToken.None);

    private ValueTask<Post?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Set<Post>().FindAsync([id], cancellationToken);
}
