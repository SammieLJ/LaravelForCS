# Security defaults

`LaraSharp.Http` ships conservative defaults for the HTTP edge. Each part has a switch. Applications made with
`larasharp new` use them.

```csharp
builder.Services.AddLaraSharpHttp();
builder.Services.AddLaraSharpSecurityDefaults(builder.Configuration);

var app = builder.Build();
app.UseLaraSharpHttp();                // first
app.UseLaraSharpSecurityDefaults();    // before authentication
```

Settings live in the `SecurityDefaults` section and are validated at start-up (a bad value stops the application).

| Setting | Default | What it does |
|---|---|---|
| `Headers:Enabled` | `true` | Adds `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` unless the response already sets them. |
| `Https:Enabled` | `true` | Redirects http to https and sends HSTS. **Not in the Development environment.** |
| `Https:Port` | discovered | The https port to redirect to. Set it when ASP.NET Core cannot find it (reverse proxy, containers). |
| `Https:HstsMaxAgeDays` | `365` | How long browsers remember to use https. |
| `RateLimit:Enabled` | `true` | Fixed-window limit per client address; over the limit: 429 problem details with `Retry-After`. |
| `RateLimit:PermitLimit` / `WindowSeconds` | `100` / `60` | Requests per window. |
| `Body:Enabled` | `true` | Rejects bodies over the limit with 413 problem details (by `Content-Length`, and by the server for bodies without one). |
| `Body:MaxBytes` | `1048576` | The limit in bytes (1 MiB). Raise it deliberately for upload endpoints. |
| `Cors:AllowedOrigins` | none | Without origins there is no CORS policy. With origins: those origins only, methods GET, POST, PUT, PATCH, DELETE, any header, never credentials. `*` and origins with a path are rejected. |

Notes:

- **Behind a reverse proxy** the client address is the proxy's unless forwarded headers are configured
  (`UseForwardedHeaders` with trusted proxies), so the rate limit would count all clients together. Configure it
  before `UseLaraSharpSecurityDefaults()`, and only trust proxies you control.
- The rate limit is per process. Several instances each keep their own counters.
- No `Content-Security-Policy` is added because it depends on what the application serves; set one if you serve HTML.
- Authentication and authorization are separate: see [authentication](authentication.md).

## Try it with the sample

`samples/Blog` uses these defaults. Start it as described in its [README](../samples/Blog/README.md#run-it), then ask
for the public route and look at the response headers:

```bash
curl -i http://localhost:5000/     # X-Content-Type-Options, X-Frame-Options, Referrer-Policy
```

The sample runs in Development, so there is no https redirect. To see the rate limit, start it with a small limit:
`SecurityDefaults__RateLimit__PermitLimit=3 dotnet run --project samples/Blog` (PowerShell: set
`$env:SecurityDefaults__RateLimit__PermitLimit = "3"` first). The fourth request in a minute gets 429.
