# ADR 0007: Authentication

- **Status:** Proposed
- **Date:** 2026-12-20
- **Needed by:** APP-03 (decisions D1 and D3 of the Sprint 5 plan were accepted)

## Decision

Use ASP.NET Core authentication. A new `LaraSharp.Authentication` package adds `AddLaraSharpAuthentication()`, which
configures JWT bearer validation from the `Authentication:Jwt` section (authority or signing key, audience, issuer).

- Missing or weak settings fail at start-up with a clear message. Keys come from user secrets or the environment, never
  from files in the repository.
- The package depends on `Microsoft.AspNetCore.Authentication.JwtBearer` and nothing else new.
- The framework has no user store, password handling, token issuing or refresh tokens. A helper that issues tokens is
  provided for tests only.

## Consequences

- Applications bring their own identity provider.
- Anonymous access is still possible until [ADR 0008](0008-authorization-conventions.md) is applied.
