# Blog sample

A small CRUD application with two resources, `/posts` and `/categories`. It is what the command-line tool
writes, so you can read it as the result of these commands (run from a checkout of this repository):

```bash
projectname new Blog --output samples --framework-path .
projectname make:resource Category --project samples/Blog --tests tests/Blog.Tests
projectname make:test Post --tests tests/Blog.Tests
```

then adding the `Category` lines that `make:resource` prints to `Program.cs`.

Two changes were made by hand because the sample lives inside this repository:

- `Blog.csproj` has no package versions. The repository manages them in `Directory.Packages.props`.
- The test project `tests/Blog.Tests` has a project file written by hand (the tool generates the test class only).

`BlogSampleTests` in `tests/ProjectName.Cli.Tests` checks that the generated files match the templates, so the
sample cannot drift from what the tool writes.

## Run it

```bash
dotnet run --project samples/Blog
```

Then call it, for example:

```bash
curl http://localhost:5000/posts
curl -X POST -H 'Content-Type: application/json' -d '{"name":"First"}' http://localhost:5000/categories
```

The port is printed on start. In Development (what `dotnet run` uses) the sample creates its SQLite database on start (`Database:EnsureCreated` in `appsettings.Development.json`), which is
only for trying it out.

## Use migrations instead

```bash
dotnet tool install --global dotnet-ef
cd samples/Blog
projectname make:migration Initial --project .
projectname migrate --project .
Database__EnsureCreated=false dotnet run
```

Delete `app.db` first if the application has already created the database with `EnsureCreated`. See `docs/data.md`.
Migration files are not committed to the sample: they depend on the database provider. CI runs this flow on a
generated application on Linux and Windows.
