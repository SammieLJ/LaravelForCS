using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using ProjectName.Validation;

namespace ProjectName.Routing;

/// <summary>Maps resource controllers onto ASP.NET Core endpoint routing.</summary>
public static class ResourceRouting
{
    /// <summary>
    /// Maps index, show, store, update and destroy routes. The controller must be registered
    /// in dependency injection. Form request rules are applied to the whole group.
    /// </summary>
    /// <param name="routes">The application or a parent route group.</param>
    /// <param name="prefix">The resource path, for example <c>/posts</c>.</param>
    /// <param name="name">Route name prefix. Defaults to the literal path segments joined with dots.</param>
    /// <returns>The route group, for adding authorization, filters or other conventions.</returns>
    public static RouteGroupBuilder MapResource<TController, TInput>(
        this IEndpointRouteBuilder routes,
        string prefix,
        string? name = null)
        where TController : class, IResourceController<TInput>
        where TInput : class
    {
        ArgumentNullException.ThrowIfNull(routes);
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        name ??= string.Join(
            '.',
            prefix.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(segment => !segment.StartsWith('{')));

        var group = routes.MapGroup(prefix).WithFormRequests();

        group.MapGet("/", ([FromServices] TController controller, CancellationToken token) =>
            controller.Index(token))
            .WithName($"{name}.index");

        group.MapGet("/{id:int}", (int id, [FromServices] TController controller, CancellationToken token) =>
            controller.Show(id, token))
            .WithName($"{name}.show");

        group.MapPost("/", ([FromBody] TInput input, [FromServices] TController controller, CancellationToken token) =>
            controller.Store(input, token))
            .WithName($"{name}.store");

        group.MapPut(
            "/{id:int}",
            (int id, [FromBody] TInput input, [FromServices] TController controller, CancellationToken token) =>
                controller.Update(id, input, token))
            .WithName($"{name}.update");

        group.MapDelete("/{id:int}", (int id, [FromServices] TController controller, CancellationToken token) =>
            controller.Destroy(id, token))
            .WithName($"{name}.destroy");

        return group;
    }
}
