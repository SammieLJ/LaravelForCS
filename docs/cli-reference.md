# CLI reference

<!-- Generated from the command definitions by CliReferenceTests. To update it, run the tests with LARASHARP_UPDATE_DOCS=1. -->

Run `larasharp list` for the commands and `larasharp <command> --help` for one command. This page lists the same text. See [the CLI page](cli.md) for how the commands behave and [getting started](getting-started.md) for a walkthrough.

## `list`

Lists the available commands.

```text
larasharp list
```

## `make:controller`

Generates a resource controller.

```text
larasharp make:controller <Name> --project <dir> [--namespace <ns>]
```

## `make:migration`

Adds an Entity Framework Core migration (runs dotnet ef migrations add).

```text
larasharp make:migration <Name> --project <dir|file> [--context <name>] [--no-build]
```

## `make:model`

Generates a model and its entity configuration.

```text
larasharp make:model <Name> --project <dir> [--namespace <ns>]
```

## `make:request`

Generates a form request with validation rules.

```text
larasharp make:request <Name> --project <dir> [--namespace <ns>]
```

## `make:resource`

Generates a model, request, controller and configuration for a resource.

```text
larasharp make:resource <Name> --project <dir> [--namespace <ns>] [--tests <dir>] [--test-namespace <ns>]
```

## `make:test`

Generates integration tests for a resource.

```text
larasharp make:test <Name> --tests <dir> [--test-namespace <ns>]
```

## `migrate`

Applies pending migrations to the database (runs dotnet ef database update).

```text
larasharp migrate --project <dir|file> [--context <name>] [--no-build]
```

## `new`

Creates a runnable application with a sample Post resource.

```text
larasharp new <Name> [--output <dir>] [--framework-path <dir> | --framework-version <version>]
```

## `queue:failed`

Lists failed jobs. Runs the application's startup code.

```text
larasharp queue:failed --project <dir|file> [--environment <name>] [--json] [--no-build] [--timeout <seconds>]
```

## `queue:retry`

Puts failed jobs back in the queue. Runs the application's startup code.

```text
larasharp queue:retry <id|all> --project <dir|file> [--environment <name>] [--no-build] [--timeout <seconds>]
```

## `route:list`

Lists the routes of an application. Runs the application's startup code.

```text
larasharp route:list --project <dir|file> [--json] [--no-build] [--timeout <seconds>]
```
