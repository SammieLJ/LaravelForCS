using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ProjectName.Routing;
using ProjectName.Web.Data;
using ProjectName.Web.Models;
using ProjectName.Web.Requests;

namespace ProjectName.Web.Controllers;

public sealed class PostController(AppDbContext db) : IResourceController<PostRequest>
{
    // Returns at most 100 items. Add paging before relying on larger lists.
    public async Task<IResult> Index(CancellationToken cancellationToken) =>
        Results.Ok(await db.Set<Post>()
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Take(100)
            .ToListAsync(cancellationToken));

    public async Task<IResult> Show(int id, CancellationToken cancellationToken) =>
        await FindAsync(id, cancellationToken) is { } item ? Results.Ok(item) : Results.NotFound();

    public async Task<IResult> Store(PostRequest input, CancellationToken cancellationToken)
    {
        var item = new Post { Name = input.Name };
        db.Add(item);
        await db.SaveChangesAsync(cancellationToken);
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
        return Results.NoContent();
    }

    private ValueTask<Post?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Set<Post>().FindAsync([id], cancellationToken);
}
