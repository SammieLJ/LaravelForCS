# Authentication

`LaraSharp.Authentication` validates JWT bearer tokens. It does not store users, handle passwords, issue tokens or
refresh them: use an identity provider (or add ASP.NET Core Identity yourself). See
[ADR 0007](decisions/0007-authentication.md).

```csharp
builder.Services.AddLaraSharpAuthentication(builder.Configuration);
```

The application's `UseAuthentication()` and `UseAuthorization()` middleware run automatically in a `WebApplication`.
Protect a route with `RequireAuthorization()`; authorization conventions for resources come in APP-04.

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
plain 401.
