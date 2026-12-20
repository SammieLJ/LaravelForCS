# ADR 0006: The command-line interface is a .NET tool with a small command framework

- **Status:** Accepted (built in Sprint 4, DEV-01 to DEV-08)
- **Date:** 2026-12-20

## Decision

`LaraSharp.Cli` is packaged as a .NET tool (`PackAsTool`, command `larasharp`) with a small internal command framework.

- A command registry, `list`, per-command `--help`, and consistent exit codes. No third-party dependency; revisit
  `System.CommandLine` only if argument parsing grows.
- Generators (`make:resource`, `make:model`, `make:request`, `make:controller`, `make:test`) and `new` use embedded
  templates.
- Migrations stay with `dotnet ef` ([ADR 0004](0004-data-foundation.md)). `make:migration` and `migrate` wrap it
  (build first, then `dotnet ef ... --no-build`); the CLI does not reimplement it.
- `route:list` starts the application, which is explicit and documented ([ADR 0005](0005-route-list.md)).
- The command reference in `docs/cli-reference.md` is generated from the command definitions and a test fails when it
  is out of date.

## Consequences

- The tool is installed with `dotnet tool install`; there is no custom installer.
- A new command is one class and one registration, with tests and a regenerated reference page.
- Commands that run user code (`route:list`, `migrate`) say so in their help.
