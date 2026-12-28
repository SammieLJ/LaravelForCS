# HTTP, routing, validation and generators

## Setup

```csharp
var builder = LaraSharpApplication.CreateBuilder(args);
builder.Services.AddLaraSharpHttp();
builder.Services.AddLaraSharpSecurityDefaults(builder.Configuration);
builder.Services.AddLaraSharpAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
    options.AddResourcePolicies("posts", policy => policy.RequireClaim("permission", "posts")));
builder.Services.AddLaraSharpData<AppDbContext>(
    (options, connectionString) => options.UseSqlite(connectionString));
builder.Services.AddScoped<PostController>();

var app = builder.Build();
app.UseLaraSharpHttp();                    // first, so it covers later middleware
app.UseLaraSharpSecurityDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.MapResource<PostController, PostRequest>("/posts").AuthorizeResource("posts");
app.Run();
```

See [security defaults](security-defaults.md) and [authentication](authentication.md) for the settings these need.

## Resource routes

| Method | Path | Action | Name |
|---|---|---|---|
| GET | `/posts` | Index | `posts.index` |
| GET | `/posts/{id}` | Show | `posts.show` |
| POST | `/posts` | Store | `posts.store` |
| PUT | `/posts/{id}` | Update | `posts.update` |
| DELETE | `/posts/{id}` | Destroy | `posts.destroy` |

Route names must be unique. Pass `name:` when two groups contain the same resource path.
`app.ListRoutes()` returns the mapped routes. `MapResource` returns the group, so ASP.NET Core
conventions such as `.RequireAuthorization()` apply, and `.AuthorizeResource("posts")` requires a policy per action
([authorization](authentication.md#authorization)).

Only arguments that derive from `FormRequest` are authorized and validated by the filter. A handler that takes a plain
type gets neither, so use a `FormRequest` for every request body. See [security](security.md).

## Error responses

| Cause | Status |
|---|---|
| `HttpException` | its status code; its message is sent to the client |
| Malformed request | 400 |
| No valid token on a protected route | 401 |
| Signed in but not allowed by a policy | 403 |
| `FormRequest.AuthorizeAsync` returns false | 403, or 401 when nobody is signed in and authentication is set up |
| Body over the size limit | 413 |
| Validation failure | 422 |
| Rate limit exceeded | 429 |
| Any other exception | 500, without details |

## Validation

Attribute rules and `Rules` also apply to nested objects, collection items and dictionary values; error keys look like
`items[0].name`. One request is limited by `FormRequestOptions` (depth 8, 1000 items per collection, 10000 objects),
which you can change with `services.Configure<FormRequestOptions>(...)`.

## Generating a resource

See [getting started](getting-started.md) for the installed tool (`larasharp make:resource ...`). From a checkout you can also run it directly:

```sh
dotnet run --project src/LaraSharp.Cli -- make:resource BlogPost \
  --project samples/LaraSharp.Web --namespace LaraSharp.Web \
  --tests tests/LaraSharp.Hosting.Tests
```

The command creates a model, an entity configuration, a form request, a controller, tests and, when
missing, `Data/AppDbContext.cs`. It prints the registration lines for `Program.cs`. The project needs
`LaraSharp.Data` and the SQLite provider. The generated tests also expect the sample's
`Database:EnsureCreated` startup block. Existing files are never overwritten. See [data access](data.md).
