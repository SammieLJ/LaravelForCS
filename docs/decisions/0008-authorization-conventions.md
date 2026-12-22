# ADR 0008: Authorization conventions

- **Status:** Accepted (owner confirmed on 2026-12-22; built in APP-04)
- **Date:** 2026-12-20
- **Needed by:** APP-04 (D2: deny anonymous by default, accepted in the Sprint 5 plan)

## Decision

Build on ASP.NET Core policies.

- `MapResource(...)` returns the route group. A new `AuthorizeResource("posts")` convention maps each action to a
  policy: `posts.index`, `posts.show`, `posts.store`, `posts.update`, `posts.destroy`. One line secures a resource and
  each action can be granted separately.
- An optional fallback policy requires an authenticated user. `AllowAnonymous()` opens a route explicitly.
- `FormRequest.AuthorizeAsync` keeps working and gets a helper that calls `IAuthorizationService` (policy and
  resource-based checks, for example "only the owner may update").
- Failures are problem details: 401 when not authenticated, 403 when not allowed.

## As built

- `AuthorizeResource("posts")` is in `LaraSharp.Routing`. It runs after the route names exist and adds the policy
  `{name}` to each action route. If the name does not match the `MapResource` name the application fails when the
  routes are built, instead of leaving the routes open. A policy that is not defined fails the request (500); it never
  allows it.
- `AddResourcePolicies("posts", policy => ...)` defines all five policies at once; defining one again grants that
  action separately.
- `RequireAuthenticatedUserByDefault()` (in `LaraSharp.Authentication`) sets the fallback policy.
- `AddLaraSharpAuthentication` registers an authorization result handler that adds problem details to 401 and 403.
- `FormRequest.CheckPolicyAsync(context, policy, resource)` runs a policy, optionally against a resource. When a
  `FormRequest` refuses an unauthenticated caller and authentication is configured, the answer is 401 instead of 403.

## Consequences

- Turning the fallback policy on changes behaviour for existing routes, so it is opt-in until the generated
  application template is updated (decided in APP-04).
