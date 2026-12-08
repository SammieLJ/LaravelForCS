# Command-line tool

`ProjectName.Cli` is packaged as a .NET tool. The command is `projectname` for now; the name follows the
project name once it has passed review.

## Install from source

```bash
dotnet pack src/ProjectName.Cli/ProjectName.Cli.csproj --configuration Release --output artifacts
dotnet tool install ProjectName.Cli --global --add-source artifacts
projectname list
```

Update with `dotnet tool update ProjectName.Cli --global --add-source artifacts` and remove with
`dotnet tool uninstall ProjectName.Cli --global`. Use `--tool-path <dir>` instead of `--global` to keep the
tool out of your user profile.

## Commands

Run `projectname list` for all commands and `projectname <command> --help` for one command.

| Command | Purpose |
|---|---|
| `list` | Lists the available commands. |
| `make:resource` | Generates a model, request, controller and configuration for a resource. |
| `make:model` | Generates a model and its entity configuration. |
| `make:request` | Generates a form request with validation rules. |
| `make:controller` | Generates a resource controller. |
| `make:test` | Generates integration tests for a resource. |
| `route:list` | Lists the routes of an application. Runs the application's startup code. |

CI packs and installs the tool on Linux and Windows and generates a resource with it, so the embedded
templates are verified from the installed package.

## Generators

`make:resource` writes everything for a resource at once. The other `make:` commands write one part each,
with the same templates, so running `make:model`, `make:request`, `make:controller` and `make:test` gives the
same files as `make:resource`.

```bash
projectname make:model Post --project src/App
projectname make:request Post --project src/App
projectname make:controller Post --project src/App
projectname make:test Post --tests tests/App.Tests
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

## route:list

```bash
projectname route:list --project samples/ProjectName.Web
projectname route:list --project samples/ProjectName.Web --json --no-build
```

The command starts the application with `dotnet run` on a random local port, so the application's startup code
runs. Options: `--json` for machine-readable output, `--no-build` to skip the build, `--timeout <seconds>`
(default 60). The application must be created with `ProjectNameApplication.CreateBuilder`. See
`docs/decisions/0005-route-list.md`.
