# Sprint 4 — Developer tooling (LaraSharp working name)

Status: proposal for review. Not built or tested (no .NET SDK was available when this was written).

## 0. Naming note (decide before DEV-01)

`AGENTS.md` currently says: use `LaraSharp` until a name passes trademark review, and do not use "Laravel" in the public name. "LaraSharp" is a working name chosen on 2026-12-06. "Lara" clearly evokes Laravel, so treat it as a risk until reviewed. Suggested handling:

- Keep `LaraSharp` in code and namespaces for now. Record LaraSharp as the working identity in README and a new ADR.
- Rename in ONE mechanical change (namespaces, csproj, slnx, folders, package IDs, templates, docs) in its own PR, only once the name is accepted. Do not mix it with feature work.
- Same for the CLI name: "artisan" is a Laravel term. The owner chose the name LaraSharp and the command `larasharp` on 2026-12-20 (ADR 0011); `sharp` was only a proposal.

## ADR 0006 (draft): CLI as a .NET global/local tool

(`docs/decisions/0005-route-list.md` already took number 0005 for the route:list approach. The decision is now written as `docs/decisions/0006-cli-as-a-tool.md`.)

- **Decision:** `LaraSharp.Cli` becomes a `dotnet tool` (`PackAsTool`) with a small internal command framework: command registry, `list`, per-command `--help`, consistent exit codes. No third-party dependency at first; revisit System.CommandLine only if parsing grows.
- Existing `make:resource` moves into this framework unchanged in behaviour.
- Migrations stay with `dotnet ef` (ADR 0004). The CLI may wrap it but does not reimplement it.
- `route:list` must not execute user code unexpectedly; see DEV-03.

## Tasks

| ID | Task | Depends on |
|---|---|---|
| DEV-01 | Command framework and `list` / `--help` | — |
| DEV-02 | Package as `dotnet tool` | DEV-01 |
| DEV-03 | `route:list` | DEV-01 |
| DEV-04 | Individual generators (`make:model`, `make:request`, `make:controller`, `make:test`) | DEV-01 |
| DEV-05 | Migration wrappers (`make:migration`, `migrate`) over `dotnet ef` | DEV-02 |
| DEV-06 | `sharp new` and `dotnet new` project template | DEV-02, DEV-04 |
| DEV-07 | Sample CRUD application | DEV-04, DEV-06 |
| DEV-08 | Onboarding guide, CLI tests on Windows and Linux CI | all |

### DEV-01 — Command framework
**Goal:** replace the hard-coded `make:resource` check in `CliApplication` with registered commands.
**Scope:** `src/LaraSharp.Cli/**`, `tests/LaraSharp.Cli.Tests/**`.
**Requirements:** `ICommand` (name, description, options, `Run`); registry; `list` prints commands; `<command> --help`; unknown command exits 1 with suggestion; keep `Run(args, output, error)` testable with writers; `make:resource` registered with identical output.
**Acceptance:** existing CLI tests still pass; new tests for list, help, unknown command, bad options.

### DEV-02 — dotnet tool packaging
**Requirements:** `PackAsTool`, `ToolCommandName` `sharp` (placeholder), `dotnet pack`, local install test via `dotnet tool install --add-source`. Templates must still load as embedded resources from the packed tool.
**Acceptance:** `sharp list` works after install on Windows 11 and Linux.

### DEV-03 — `route:list`
**Open decision (ADR):** how to read routes. Options: (a) run the app's host with a special environment flag and dump `EndpointDataSource` (accurate, executes app startup); (b) test-server style, same idea; (c) static analysis (inaccurate). Recommend (a) with an explicit flag, clear warning that startup code runs.
**Requirements:** method, path, name, handler, middleware/filters where available; `--json`.
**Acceptance:** sample app lists its resource routes; failing startup gives a readable error.

### DEV-04 — Generators
`make:model`, `make:request`, `make:controller`, `make:test`, reusing the templates and the safety rule "write nothing if any target exists". Shared name/namespace validation with `make:resource`. Optional `--force` is out of scope.

### DEV-05 — Migration wrappers
Thin wrappers around `dotnet ef migrations add` and `database update`. Detect missing `dotnet-ef` and print the install command. No own migration engine.

### DEV-06 — Project template
`sharp new <Name>` and a `dotnet new` template pack producing a runnable app with Hosting, routing, data (SQLite default) and one sample resource. Template must build with no manual edits.

### DEV-07 — Sample CRUD application
`samples/` app created via the CLI, with tests, showing the end-to-end flow: generate resource, add migration, run, call API.

### DEV-08 — Onboarding and CI
Quick-start (install tool, new app, first resource, first migration), CLI reference generated from `list`/`--help`, CI matrix windows-latest + ubuntu-latest.

## Exit criteria
Clean Release build and tests on .NET 10; `sharp new` app builds and runs; `route:list` and generators covered by tests; documented limits (integer keys, simple pluralization).
