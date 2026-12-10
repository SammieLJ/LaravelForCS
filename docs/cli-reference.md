# CLI reference

<!-- Generated from the command definitions by CliReferenceTests. To update it, run the tests with PROJECTNAME_UPDATE_DOCS=1. -->

Run `projectname list` for the commands and `projectname <command> --help` for one command. This page lists the same text. See [the CLI page](cli.md) for how the commands behave and [getting started](getting-started.md) for a walkthrough.

## `list`

Lists the available commands.

```text
projectname list
```

## `make:controller`

Generates a resource controller.

```text
projectname make:controller <Name> --project <dir> [--namespace <ns>]
```

## `make:migration`

Adds an Entity Framework Core migration (runs dotnet ef migrations add).

```text
projectname make:migration <Name> --project <dir|file> [--context <name>] [--no-build]
```

## `make:model`

Generates a model and its entity configuration.

```text
projectname make:model <Name> --project <dir> [--namespace <ns>]
```

## `make:request`

Generates a form request with validation rules.

```text
projectname make:request <Name> --project <dir> [--namespace <ns>]
```

## `make:resource`

Generates a model, request, controller and configuration for a resource.

```text
projectname make:resource <Name> --project <dir> [--namespace <ns>] [--tests <dir>] [--test-namespace <ns>]
```

## `make:test`

Generates integration tests for a resource.

```text
projectname make:test <Name> --tests <dir> [--test-namespace <ns>]
```

## `migrate`

Applies pending migrations to the database (runs dotnet ef database update).

```text
projectname migrate --project <dir|file> [--context <name>] [--no-build]
```

## `new`

Creates a runnable application with a sample Post resource.

```text
projectname new <Name> [--output <dir>] [--framework-path <dir> | --framework-version <version>]
```

## `route:list`

Lists the routes of an application. Runs the application's startup code.

```text
projectname route:list --project <dir|file> [--json] [--no-build] [--timeout <seconds>]
```
