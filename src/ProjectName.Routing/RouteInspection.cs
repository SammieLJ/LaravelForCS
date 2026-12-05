using Microsoft.AspNetCore.Routing;

namespace ProjectName.Routing;

/// <summary>A mapped route.</summary>
/// <param name="Methods">Comma-separated HTTP methods, or <c>*</c> when unrestricted.</param>
/// <param name="Pattern">The route pattern.</param>
/// <param name="Name">The endpoint name, if any.</param>
public sealed record RouteDescription(string Methods, string Pattern, string? Name);

/// <summary>Lists the routes of an application.</summary>
public static class RouteInspection
{
    /// <summary>Returns the routes mapped so far, ordered by pattern and method.</summary>
    public static IReadOnlyList<RouteDescription> ListRoutes(this IEndpointRouteBuilder routes)
    {
        ArgumentNullException.ThrowIfNull(routes);

        return routes.DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => new RouteDescription(
                endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { HttpMethods.Count: > 0 } metadata
                    ? string.Join(',', metadata.HttpMethods)
                    : "*",
                endpoint.RoutePattern.RawText ?? string.Empty,
                endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName))
            .OrderBy(route => route.Pattern, StringComparer.Ordinal)
            .ThenBy(route => route.Methods, StringComparer.Ordinal)
            .ToArray();
    }
}
