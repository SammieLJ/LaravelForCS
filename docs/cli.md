# Command-line tool

`LaraSharp.Cli` is packaged as a .NET tool. The command is `larasharp`.

## Install from source

```bash
dotnet pack src/LaraSharp.Cli/LaraSharp.Cli.csproj --configuration Release --output artifacts
dotnet tool install LaraSharp.Cli --global --add-source artifacts
larasharp list
```

Update with `dotnet tool update LaraSharp.Cli --global --add-source artifacts` and remove with
`dotnet tool uninstall LaraSharp.Cli --global`. Use `--tool-path <dir>` instead of `--global` to keep the
tool out of your user profile.

## Commands

Run `larasharp list` for all commands and `larasharp <command> --help` for one command.

| Command | Purpose |
|---|---|
| `list` | Lists the available commands. |
| `make:resource` | Generates a model, request, controller and configuration for a resource. |
| `make:model` | Generates a model and its entity configuration. |
| `make:request` | Generates a form request with validation rules. |
| `make:controller` | Generates a resource controller. |
| `make:test` | Generates integration tests for a resource. |
| `make:migration` | Adds a migration (runs `dotnet ef migrations add`). |
| `migrate` | Applies pending migrations (runs `dotnet ef database update`). |
| `new` | Creates a runnable application with a sample Post resource. |
| `queue:failed` | Lists failed jobs. Runs the application's startup code. |
| `queue:retry` | Puts failed jobs back in the queue. Runs the application's startup code. |
| `route:list` | Lists the routes of an application. Runs the application's startup code. |

CI packs and installs the tool on Linux and Windows and generates a resource with it, so the embedded
templates are verified from the installed package.

## New application

```bash
larasharp new Blog --framework-path /path/to/framework-checkout
cd Blog && dotnet run
```

`new <Name>` creates `<Name>/` in the current directory (or `--output <dir>`) with a project file, `Program.cs`,
`appsettings.json`, a `.gitignore` and a sample `Post` resource (model, configuration, request, controller and
`AppDbContext`, the same files as `make:resource`). It uses SQLite and creates the database on start, which is only for
trying things out, and only in Development (`appsettings.Development.json`, selected by `Properties/launchSettings.json`);
use migrations for data you keep.

The application refuses anonymous requests, applies the [security defaults](security-defaults.md) and needs a token
signing key (or an identity provider) to start: the project gets a `UserSecretsId`, and no key is written into its
files. See [getting started](getting-started.md).

- The name becomes the namespace. Use letters, digits and underscores, with dots between parts. Names whose
  first part is `Post`, `Program`, `Results`, `Task`, `LaraSharp`, `Microsoft` or `System` are refused.
- `--framework-path <dir>` points at a checkout of this repository and writes project references to it. The
  framework packages are not published yet, so this is how to use it today.
- `--framework-version <version>` writes package references instead, for when the packages are published or
  available from a local source. Without either option the version of the tool is used.
- The project references `Microsoft.EntityFrameworkCore.Design`, so `make:migration` works without further edits.
- `samples/Blog` is an application made this way, with a second resource and tests. See its README.
- Nothing is written into a directory that already has files in it.
- CI creates an application this way on Linux and Windows and builds it. It also adds a resource, runs
  `make:migration` and `migrate` with a real `dotnet ef`, and on Linux starts the application and calls it.
- A `dotnet new` template pack is not provided yet; `new` is the supported way.

## Generators

`make:resource` writes everything for a resource at once. The other `make:` commands write one part each,
with the same templates, so running `make:model`, `make:request`, `make:controller` and `make:test` gives the
same files as `make:resource`.

```bash
larasharp make:model Post --project src/App
larasharp make:request Post --project src/App
larasharp make:controller Post --project src/App
larasharp make:test Post --tests tests/App.Tests
```

- `--project` is the application directory and must exist. The namespace defaults to its folder name; set it
  with `--namespace`.
- `make:test` takes `--tests` (an existing directory) and `--test-namespace`. It needs no `--project`.
- `make:model` also writes the entity configuration, which registers the model with the context. The shared
  `AppDbContext` is written with the model or the controller only when it is missing.
- Nothing is written when any target file already exists. There is no `--force` yet.
- Every command prints the lines to add to `Program.cs`. The tool does not edit your code.
- The generated controller and tests expect the model, request and route name `Name`, `NameRequest` and the
  plural kebab-case route (`BlogPost` becomes `/blog-posts`), as `make:resource` does.

## Migrations

Migrations stay with Entity Framework Core (ADR 0004). These commands only wrap `dotnet ef`:

```bash
dotnet tool install --global dotnet-ef        # once
larasharp make:migration CreatePosts --project src/App
larasharp migrate --project src/App
```

- `--project` is a project directory or a `.csproj` file. Optional: `--context <name>` when the project has
  several contexts, and `--no-build` to skip the build.
- The migration name must be PascalCase letters and digits, because it becomes a class name.
- If `dotnet-ef` is missing, the command prints the install command and stops. The project also needs a
  reference to `Microsoft.EntityFrameworkCore.Design` (see `docs/data.md`).
- Unless you pass `--no-build`, the project is built first (which also restores its packages, as `dotnet ef`
  needs on a new project), then `dotnet ef` runs with `--no-build`.
- The commands run in the project's directory, show the output of `dotnet build` and `dotnet ef` and return 0 or 1.
- Review each migration before you apply it. `migrate` changes the database named by the project's
  configuration, so check the connection string first.

## queue:failed and queue:retry

```bash
larasharp queue:failed --project . --environment Development
larasharp queue:retry 12 --project . --environment Development
larasharp queue:retry all --project . --environment Development
```

For applications that use `AddLaraSharpQueue<TContext>`. The tool runs the application with `dotnet run`, so its
startup code runs and it uses the database it is configured for. The application does the one operation and stops:
the worker and the scheduler stay off and any request is answered with 503.

Without `--environment`, the environment is `ASPNETCORE_ENVIRONMENT` of your shell, or else Production. A new
application keeps its development key and settings under `Development`. Check which database you are about to change.

A retried job starts again with no attempts counted. `queue:failed` lists at most the newest 1000 jobs; error messages
can contain private data.

## route:list

```bash
larasharp route:list --project samples/LaraSharp.Web
larasharp route:list --project samples/LaraSharp.Web --json --no-build
```

The command starts the application with `dotnet run` on a random local port, so the application's startup code
runs. Options: `--json` for machine-readable output, `--no-build` to skip the build, `--timeout <seconds>`
(default 60). The application must be created with `LaraSharpApplication.CreateBuilder`. See
`docs/decisions/0005-route-list.md`.
