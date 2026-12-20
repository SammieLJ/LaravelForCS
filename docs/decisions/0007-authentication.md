# ADR 0007: Authentication

- **Status:** Accepted (owner confirmed on 2026-12-20; built in APP-03)
- **Date:** 2026-12-20
- **Needed by:** APP-03 (decisions D1 and D3 of the Sprint 5 plan were accepted)

## Decision

Use ASP.NET Core authentication. A new `LaraSharp.Authentication` package adds `AddLaraSharpAuthentication()`, which
configures JWT bearer validation from the `Authentication:Jwt` section (authority or signing key, audience, issuer).

- Missing or weak settings fail at start-up with a clear message. Keys come from user secrets or the environment, never
  from files in the repository.
- The package depends on `Microsoft.AspNetCore.Authentication.JwtBearer` and nothing else new.
- The framework has no user store, password handling, token issuing or refresh tokens. A token issuer for tests lives in
  the test project (`TestTokens`) and is not part of the package.

## Rules enforced at start-up

- `Audience` is required. Exactly one of `Authority` and `SigningKey` is set.
- `SigningKey`: at least 32 characters with at least 10 distinct ones, and `Issuer` is required.
- `Authority` must be https unless `RequireHttpsMetadata` is false.
- Tokens must be signed, unexpired (clock skew one minute), and carry the audience and issuer. Symmetric keys accept
  HS256, HS384 and HS512 only. Claims are not remapped, and the `name` claim is the identity name.
- Error messages never contain the key.

## Consequences

- Applications bring their own identity provider.
- Anonymous access is still possible until [ADR 0008](0008-authorization-conventions.md) is applied.
