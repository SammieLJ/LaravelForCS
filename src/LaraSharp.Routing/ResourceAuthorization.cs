using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace LaraSharp.Routing;

/// <summary>Per-action authorization for resources mapped with <see cref="ResourceRouting.MapResource{TController, TInput}"/>.</summary>
public static class ResourceAuthorization
{
    /// <summary>The five resource actions, as they appear in route and policy names.</summary>
    public static IReadOnlyList<string> Actions { get; } = ["index", "show", "store", "update", "destroy"];

    /// <summary>The policy that guards one action of a resource, for example <c>posts.update</c>.</summary>
    public static string PolicyName(string resource, string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return $"{resource}.{action}";
    }

    /// <summary>
    /// Requires the policy <c>{resource}.{action}</c> on each action route of the group
    /// (<c>posts.index</c>, <c>posts.show</c>, <c>posts.store</c>, <c>posts.update</c>, <c>posts.destroy</c>).
    /// Define the policies with <see cref="AddResourcePolicies"/> or <c>AddPolicy</c>; a route whose policy is not
    /// defined fails instead of being allowed. <paramref name="resource"/> must be the route name prefix used by
    /// <c>MapResource</c>, otherwise the application fails when the routes are built.
    /// </summary>
    public static RouteGroupBuilder AuthorizeResource(this RouteGroupBuilder group, string resource)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        // Finally conventions run after every other convention, so the route names set by MapResource exist.
        ((IEndpointConventionBuilder)group).Finally(builder =>
        {
            var name = builder.Metadata.OfType<IEndpointNameMetadata>().LastOrDefault()?.EndpointName;
            var dot = name?.LastIndexOf('.') ?? -1;
            if (name is null || dot < 0 || !Actions.Contains(name[(dot + 1)..]))
            {
                return;
            }

            if (name[..dot] != resource)
            {
                throw new InvalidOperationException(
                    $"AuthorizeResource(\"{resource}\") does not match the route name '{name}'. " +
                    "Pass the same name that MapResource uses.");
            }

            builder.Metadata.Add(new AuthorizeAttribute(name));
        });

        return group;
    }

    /// <summary>
    /// Defines the five policies of a resource with the same requirements. Define a policy for one action again
    /// afterwards to grant that action separately.
    /// </summary>
    public static AuthorizationOptions AddResourcePolicies(
        this AuthorizationOptions options,
        string resource,
        Action<AuthorizationPolicyBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(configure);

        foreach (var action in Actions)
        {
            options.AddPolicy(PolicyName(resource, action), configure);
        }

        return options;
    }
}
