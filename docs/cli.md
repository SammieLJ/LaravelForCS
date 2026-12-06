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

CI packs and installs the tool on Linux and Windows and generates a resource with it, so the embedded
templates are verified from the installed package.
