# ADR 0008: Authorization conventions

- **Status:** Proposed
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

## Consequences

- Turning the fallback policy on changes behaviour for existing routes, so it is opt-in until the generated
  application template is updated (decided in APP-04).
