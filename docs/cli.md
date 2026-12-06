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
| `route:list` | Lists the routes of an application. Runs the application's startup code. |

CI packs and installs the tool on Linux and Windows and generates a resource with it, so the embedded
templates are verified from the installed package.

## route:list

```bash
projectname route:list --project samples/ProjectName.Web
projectname route:list --project samples/ProjectName.Web --json --no-build
```

The command starts the application with `dotnet run` on a random local port, so the application's startup code
runs. Options: `--json` for machine-readable output, `--no-build` to skip the build, `--timeout <seconds>`
(default 60). The application must be created with `ProjectNameApplication.CreateBuilder`. See
`docs/decisions/0005-route-list.md`.
