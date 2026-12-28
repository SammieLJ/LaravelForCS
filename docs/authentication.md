# Authentication

`LaraSharp.Authentication` validates JWT bearer tokens. It does not store users, handle passwords, issue tokens or
refresh them: use an identity provider (or add ASP.NET Core Identity yourself). See
[ADR 0007](decisions/0007-authentication.md).

```csharp
builder.Services.AddLaraSharpAuthentication(builder.Configuration);
```

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

A `WebApplication` adds this middleware by itself when you leave the two calls out, but then it runs before your own
middleware. Call them yourself after `UseLaraSharpSecurityDefaults()`, so that the rate limit and the other
[security defaults](security-defaults.md) apply before a token is checked. Protect a route with
`RequireAuthorization()`, or a whole resource as described under [Authorization](#authorization).

## Settings (`Authentication:Jwt`)

| Setting | Meaning |
|---|---|
| `Audience` | Required. Tokens must be issued for it. |
| `Authority` | The identity provider's address (https). Keys and issuer are discovered from it. |
| `SigningKey` | A shared secret instead of `Authority`: at least 32 characters, at least 10 distinct. |
| `Issuer` | Required with `SigningKey`, optional with `Authority`. |
| `RequireHttpsMetadata` | Default `true`. Turn off only for a local identity provider. |

Set exactly one of `Authority` and `SigningKey`. Invalid settings stop the application at start-up, and the message
never contains the key. Keep the key out of the repository:

```bash
dotnet user-secrets set "Authentication:Jwt:SigningKey" "<at least 32 random characters>"
```

or use the environment variable `Authentication__Jwt__SigningKey`.

## What is checked

Signature (HMAC algorithms only for a shared key; unsigned tokens are rejected), expiry (one minute of clock skew),
audience and issuer. Claims are not renamed, and the `name` claim becomes `User.Identity.Name`. Rejected tokens get a
401. In Development the `WWW-Authenticate` header says why (for example an expired token); in other environments it
does not, and the reason is only logged.

## Authorization

Protect a resource with one line, and define the policies once. See [ADR 0008](decisions/0008-authorization-conventions.md).

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddResourcePolicies("posts", policy => policy.RequireClaim("permission", "posts"));
    options.AddPolicy("posts.destroy", policy => policy.RequireClaim("permission", "admin")); // one action, separately
    options.RequireAuthenticatedUserByDefault();   // optional: every route needs a user unless AllowAnonymous()
});

app.MapResource<PostController, PostRequest>("/posts").AuthorizeResource("posts");
app.MapGet("/health", () => "ok").AllowAnonymous();
```

- Actions are guarded by the policies `posts.index`, `posts.show`, `posts.store`, `posts.update` and `posts.destroy`.
  The name passed to `AuthorizeResource` must be the route name prefix of `MapResource`, otherwise the application fails.
- Not signed in: 401. Signed in but not allowed: 403. Both bodies are problem details.
- In a `FormRequest`, call `CheckPolicyAsync(context, "policy", resource)` from `AuthorizeAsync`, for example to let only
  the owner update (resource-based authorization with an `AuthorizationHandler<TRequirement, TResource>`).
- Applications made with `larasharp new` turn on `RequireAuthenticatedUserByDefault()`. `samples/Blog` also shows a
  policy per resource.

## Local development tokens

`scripts/dev-token.sh` and `scripts/dev-token.ps1` print a one-hour HS256 token:
`dev-token.sh [--project <dir>] <issuer-and-audience> [permission ...]` (PowerShell: `-Project <dir>`). With a project the
key comes from its user secrets, otherwise from the `Authentication__Jwt__SigningKey` environment variable. They are
helpers for trying an application on your machine. The framework packages do not issue tokens.

## Try it with the sample

`samples/Blog` needs a signing key in its user secrets and a token with the right `permission`. The commands are in
the [sample's README](../samples/Blog/README.md#run-it). What to expect from `GET /posts`:

| Request | Status |
|---|---|
| Without a token | 401 |
| `scripts/dev-token.sh --project samples/Blog Blog` (no permission) | 403 |
| `scripts/dev-token.sh --project samples/Blog Blog posts` | 200 |
