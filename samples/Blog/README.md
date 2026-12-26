# Blog sample

A small CRUD application with two resources, `/posts` and `/categories`. It is what the command-line tool
writes, so you can read it as the result of these commands (run from a checkout of this repository):

```bash
larasharp new Blog --output samples --framework-path .
larasharp make:resource Category --project samples/Blog --tests tests/Blog.Tests
larasharp make:test Post --tests tests/Blog.Tests
```

then adding the `Category` lines that `make:resource` prints to `Program.cs`.

Two changes were made by hand because the sample lives inside this repository:

- `Blog.csproj` has no package versions. The repository manages them in `Directory.Packages.props`.
- The test project `tests/Blog.Tests` has a project file written by hand (the tool generates the test class only).

`BlogSampleTests` in `tests/LaraSharp.Cli.Tests` checks that the generated files match the templates, except
`PostController.cs` and `Program.cs`, which are extended as described below. `Program.cs` must still contain every
line that `new` writes.

## What is added by hand

On top of the generated files (Sprint 5):

- a policy per resource: the token needs the claim `permission` with the value `posts` or `categories`;
- the post list is cached for up to 30 seconds (`Controllers/PostController.cs`);
- creating, updating or deleting a post raises `PostChanged`, and a listener in `Events/` drops the cached list.

The cache is in the memory of one process. With several instances, another instance can serve the old list until the
entry expires.

## Run it

From the repository root, store a signing key once (bash; for PowerShell see `docs/getting-started.md`):

```bash
dotnet user-secrets set "Authentication:Jwt:SigningKey" "$(openssl rand -base64 48)" --project samples/Blog
dotnet run --project samples/Blog
```

In a second terminal:

```bash
TOKEN="$(scripts/dev-token.sh --project samples/Blog Blog posts categories)"
# PowerShell: $token = .\scripts\dev-token.ps1 -Project samples/Blog Blog posts categories
curl -H "Authorization: Bearer $TOKEN" http://localhost:5000/posts
curl -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"name":"First"}' http://localhost:5000/categories
```

The port is printed on start. In Development (what `dotnet run` uses) the sample creates its SQLite database on start (`Database:EnsureCreated` in `appsettings.Development.json`), which is
only for trying it out. An `Authentication__Jwt__SigningKey`
environment variable wins over user secrets.

## Use migrations instead

```bash
dotnet tool install --global dotnet-ef
cd samples/Blog
larasharp make:migration Initial --project .
larasharp migrate --project .
Database__EnsureCreated=false dotnet run
```

Delete `app.db` first if the application has already created the database with `EnsureCreated`. See `docs/data.md`.
Migration files are not committed to the sample: they depend on the database provider. CI runs this flow on a
generated application on Linux and Windows.
