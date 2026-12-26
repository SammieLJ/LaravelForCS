# Getting started

This guide takes you from nothing to a running application with a database, a second resource, a migration and
tests. It uses the command-line tool; see the [CLI reference](cli-reference.md) for every command and
[the CLI page](cli.md) for details.

The framework packages are not published yet, so everything below works from a checkout of this repository. The
tool is called `larasharp` and the namespaces start with `LaraSharp`.

## 1. What you need

- The .NET 10 SDK (`dotnet --version` should print 10.x). Windows 11, Linux and macOS work; CI runs on Linux and Windows.
- Git, to get the framework: `git clone https://github.com/SammieLJ/LaravelForCS.git`
- Optional: `dotnet-ef`, only for migrations (step 6).

Commands are shown for a bash-like shell. In PowerShell, set an environment variable with
`$env:Name = "value"` instead of `Name=value`, and use `\` or `/` in paths as you like.

## 2. Install the tool

From the checkout:

```sh
dotnet pack src/LaraSharp.Cli/LaraSharp.Cli.csproj --configuration Release --output artifacts
dotnet tool install LaraSharp.Cli --global --add-source artifacts
larasharp list
```

`larasharp list` prints the commands. If the shell does not find `larasharp`, add the .NET tools folder to your
`PATH` (`~/.dotnet/tools`, or `%USERPROFILE%\.dotnet\tools` on Windows) and open a new shell.

## 3. Create an application

Go to the folder where the application should live and run, with the path to your checkout:

```sh
larasharp new Blog --framework-path /path/to/LaravelForCS
cd Blog
```

`new` creates `Blog/` with a project file, `Program.cs`, `appsettings.json` and a sample `Post` resource.

The application refuses anonymous requests and does not start without a key to check tokens with. It never writes the
key into the project; keep it in user secrets. For local work, make a random one and keep it in a variable too, so that
you can create a token with it:

```sh
export Authentication__Jwt__SigningKey="$(openssl rand -base64 48)"
dotnet user-secrets set "Authentication:Jwt:SigningKey" "$Authentication__Jwt__SigningKey"
dotnet run
```

In PowerShell:

```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$env:Authentication__Jwt__SigningKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Authentication:Jwt:SigningKey" $env:Authentication__Jwt__SigningKey
dotnet run
```

The application prints its address on start (usually `http://localhost:5000`). In a second terminal, set
`Authentication__Jwt__SigningKey` to the same value (`dotnet user-secrets list` shows it), create a one-hour
development token and call the application:

```sh
TOKEN="$(/path/to/LaravelForCS/scripts/dev-token.sh Blog)"      # PowerShell: $token = /path/to/LaravelForCS/scripts/dev-token.ps1 Blog
curl http://localhost:5000/                                      # open to everyone
curl -i http://localhost:5000/posts                              # 401 without a token
curl -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"name":"First post"}' http://localhost:5000/posts
curl -H "Authorization: Bearer $TOKEN" http://localhost:5000/posts
curl -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"name":""}' http://localhost:5000/posts   # 422
```

In Windows PowerShell use `curl.exe` and `$token`. If PowerShell refuses to run the script, start it with
`powershell -ExecutionPolicy Bypass -File ...`.

The script is only for trying things out. A real application gets tokens from an identity provider: set
`Authentication:Jwt:Authority` to it instead of a signing key. See [authentication](authentication.md).

In Development, which `dotnet run` uses through `Properties/launchSettings.json`, the application creates its SQLite database `app.db` when it starts (`Database:EnsureCreated` in `appsettings.Development.json`). In other environments it does not. That is only for trying
things out; step 6 replaces it with migrations.

## 4. Add a resource

```sh
larasharp make:resource Category --project .
```

It writes a model, an entity configuration, a form request and a controller, and prints the lines to add to
`Program.cs`. The project already registers the database context, so skip that first line and add the other two:

```csharp
builder.Services.AddScoped<Blog.Controllers.CategoryController>();   // before builder.Build()
app.MapResource<Blog.Controllers.CategoryController, Blog.Requests.CategoryRequest>("/categories");   // after
```

Run again and use `/categories` the same way as `/posts`, with a token (every route needs one unless it says
`AllowAnonymous()`). The resource has five routes; see them with:

```sh
larasharp route:list --project .
```

`route:list` starts the application to read its routes, so its startup code runs (and it needs the signing key from
user secrets).

Use the other generators when you only need one part: `make:model`, `make:request`, `make:controller` and `make:test`.
Nothing is overwritten: a command that would replace a file stops without writing anything.

## 5. Make it your own

A generated model has an integer `Id` and a `Name`. Add your own properties by editing four files, as for any ASP.NET Core
application: the model in `Models/`, its configuration in `Data/` (column lengths, indexes), the form request in
`Requests/` (validation attributes) and the controller in `Controllers/` (what `Store` and `Update` copy). The
controller works on `AppDbContext` directly with LINQ, so use any Entity Framework Core feature. See [data access](data.md)
and [HTTP, routing and validation](http-and-routing.md).

## 6. Use migrations

Install the Entity Framework Core tool once, then create and apply a migration:

```sh
dotnet tool install --global dotnet-ef
larasharp make:migration Initial --project .
larasharp migrate --project .
```

The commands build the project, run `dotnet ef`, and show its output. If you already ran the application with
`EnsureCreated`, delete `app.db` first (the database is then created by the migration), and switch `EnsureCreated` off
when you run:

```sh
Database__EnsureCreated=false dotnet run
```

(or set `"Database": { "EnsureCreated": false }` in `appsettings.Development.json`). After each model change, add another migration
with a new name. Review each migration before applying it: `migrate` changes the database named in `ConnectionStrings:Default`.

To use PostgreSQL, add `Npgsql.EntityFrameworkCore.PostgreSQL`, call `UseNpgsql` instead of `UseSqlite`, and keep the password
out of source control (for example with `dotnet user-secrets`). Migrations belong to one provider.

## 7. Add tests

The generated tests start the application in memory and call its routes. Put them in a test project that references the
application and `Microsoft.AspNetCore.Mvc.Testing` (plus xunit). Then:

```sh
larasharp make:test Post --tests ../Blog.Tests
```

The `--tests` directory must already exist, and the namespace defaults to its folder name (`Blog.Tests`). `samples/Blog` and `tests/Blog.Tests` in this repository are a complete example: an application made with `new` and
`make:resource`, and a test project made with `make:test`. The tests give each run its own SQLite database.

## Limits to know about

- The framework is a scaffold and is not production-ready. Public APIs may change. New applications include
  token authentication; [caching](caching.md) is a prototype and [events](events.md) run in process only.
- Generated resources use integer keys, one input type, and return at most 100 items from the list action.
- Request validation covers nested objects, collection items and dictionary values (keys like `items[0].name`) up to
  `FormRequestOptions` limits: depth 8, 1000 items per collection, 10000 objects per request.
- `route:list` shows methods, patterns, names and handlers, not middleware or filters.
- The packages are not published, so applications reference a checkout (`--framework-path`) until they are.
- The migration commands wrap `dotnet ef`; the framework adds no migration tooling of its own.

## Where to go next

- [CLI reference](cli-reference.md) and [CLI details](cli.md)
- [Data access](data.md) and [HTTP, routing and validation](http-and-routing.md)
- [Authentication and authorization](authentication.md), [security defaults](security-defaults.md), [caching](caching.md), [events](events.md)
- [Architecture](../ARCHITECTURE.md), [roadmap](../ROADMAP.md) and [contributing](../CONTRIBUTING.md)
