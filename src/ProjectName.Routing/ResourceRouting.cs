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

        // The handlers are declared as Delegate variables because the ASP.NET Core route handler
        // analyzer throws (AD0001) on inline lambdas that use these generic type parameters.
        Delegate index = ([FromServices] TController controller, CancellationToken token) =>
            controller.Index(token);

        Delegate show = (int id, [FromServices] TController controller, CancellationToken token) =>
            controller.Show(id, token);

        Delegate store = ([FromBody] TInput input, [FromServices] TController controller, CancellationToken token) =>
            controller.Store(input, token);

        Delegate update =
            (int id, [FromBody] TInput input, [FromServices] TController controller, CancellationToken token) =>
                controller.Update(id, input, token);

        Delegate destroy = (int id, [FromServices] TController controller, CancellationToken token) =>
            controller.Destroy(id, token);

        group.MapGet("/", index).WithName($"{name}.index");
        group.MapGet("/{id:int}", show).WithName($"{name}.show");
        group.MapPost("/", store).WithName($"{name}.store");
        group.MapPut("/{id:int}", update).WithName($"{name}.update");
        group.MapDelete("/{id:int}", destroy).WithName($"{name}.destroy");

        return group;
    }
}
