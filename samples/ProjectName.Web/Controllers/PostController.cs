using Microsoft.AspNetCore.Http;
using ProjectName.Routing;
using ProjectName.Web.Models;
using ProjectName.Web.Requests;

namespace ProjectName.Web.Controllers;

public sealed class PostController(PostStore store) : IResourceController<PostRequest>
{
    public Task<IResult> Index(CancellationToken cancellationToken) =>
        Task.FromResult(Results.Ok(store.All()));

    public Task<IResult> Show(int id, CancellationToken cancellationToken) =>
        Task.FromResult(store.Find(id) is { } item ? Results.Ok(item) : Results.NotFound());

    public Task<IResult> Store(PostRequest input, CancellationToken cancellationToken)
    {
        var item = store.Add(input.Name);
        return Task.FromResult(Results.CreatedAtRoute("posts.show", new { id = item.Id }, item));
    }

    public Task<IResult> Update(int id, PostRequest input, CancellationToken cancellationToken) =>
        Task.FromResult(store.Update(id, input.Name) is { } item ? Results.Ok(item) : Results.NotFound());

    public Task<IResult> Destroy(int id, CancellationToken cancellationToken) =>
        Task.FromResult(store.Remove(id) ? Results.NoContent() : Results.NotFound());
}
