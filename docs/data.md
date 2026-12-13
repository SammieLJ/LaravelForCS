# Data access

`ProjectName.Data` adds small conventions to Entity Framework Core. It does not replace it.

## Setup

Reference `ProjectName.Data` and a provider package, then register the context:

```csharp
builder.Services.AddProjectNameData<AppDbContext>(
    (options, connectionString) => options.UseSqlite(connectionString));
```

```json
{ "ConnectionStrings": { "Default": "Data Source=app.db" } }
```

For PostgreSQL, reference `Npgsql.EntityFrameworkCore.PostgreSQL` and call `UseNpgsql`.
Keep passwords out of source control, for example with `dotnet user-secrets`.

A context derived from `ConventionDbContext` applies every `IEntityTypeConfiguration<T>` in its
assembly. A plain `DbContext` works as well.

## Queries and transactions

Use `DbContext`, LINQ, transactions and provider APIs directly:

```csharp
var posts = await db.Set<Post>().AsNoTracking().OrderBy(post => post.Id).ToListAsync(token);
```

## Prototype facade

`ProjectName.Data.Prototypes` contains `ModelSet<T>` and `PaginateAsync`. Their shape may change.

## Migrations

Add `Microsoft.EntityFrameworkCore.Design` to the application project, using the same version as the
other EF Core packages. Then:

```sh
dotnet tool install --global dotnet-ef
dotnet ef migrations add CreatePosts --project path/to/App
dotnet ef database update --project path/to/App
```

Review each migration before applying it. Migrations are specific to one provider.

The samples create their schema with `EnsureCreated` (`Database:EnsureCreated`), set to `true` in
`appsettings.Development.json` only, so it never applies in production. That is only for trying things
out and cannot be combined with migrations: set it to `false` and delete `app.db` first.

## Tests

SQLite tests always run. To include PostgreSQL, set `PROJECTNAME_TEST_POSTGRES` to a server
connection string whose user may create databases.
