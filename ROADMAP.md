# Roadmap

This roadmap is directional, not a release promise. Estimates from the originating planning discussion assumed intensive solo development supported by AI tools (about 20–30 hours weekly); scope and quality gates matter more than calendar dates.

## Sprint 1 — Foundation

**Goal:** establish a buildable repository and prove a new app can start and serve one endpoint.

- Repository guidance, architecture, contribution and license decision notes.
- .NET 10 solution, package conventions, nullable/C# settings.
- Abstractions and hosting projects with one framework bootstrap API.
- Runnable sample and endpoint integration test.
- GitHub Actions restore/build/test workflow.
- Ten detailed task specifications in `docs/tasks/`.

**Exit:** clean Release build and tests on .NET 10; sample returns the documented response; no public-facing trademarked project name.

## Sprint 2 — HTTP and routing

- Define framework route registration ergonomics over ASP.NET Core endpoint routing.
- Route parameters, async handlers, groups, names, and route inspection.
- Middleware conventions and exception-to-response policy.
- Integration tests covering status codes, binding, 404, and middleware ordering.

## Sprint 3 — Data foundation

- EF Core registration and configuration conventions.
- Provider test matrix for SQLite and PostgreSQL.
- Document direct `DbContext`/LINQ workflow and migrations.
- Prototype (do not prematurely freeze) typed query/model facade.

## Sprint 4 — Developer tooling

Status: done. Plan and task list: `docs/sprint-4-developer-tooling.md`.

- CLI command framework with `list` and `--help`, packaged as a .NET tool (installed in CI on Linux and Windows).
- `route:list` (ADR 0005): runs the application and reads a route dump.
- Generators `make:resource`, `make:model`, `make:request`, `make:controller` and `make:test`.
- `make:migration` and `migrate` as wrappers over `dotnet ef`, run for real in CI on Linux and Windows.
- `new` creates a runnable application; `samples/Blog` is an example made with the tool.
- Onboarding guide (`docs/getting-started.md`) and a CLI reference generated from the command definitions.
- Build and tests run on Linux and Windows.

Left for later:

- A `dotnet new` template pack. The framework packages are not published, so `new --framework-path` is the working route.
- The formal trademark review of the name LaraSharp (the name and the `larasharp` command were approved by the owner on 2026-12-20).
- Middleware and filters in `route:list`.

**Exit:** clean Release build and tests on .NET 10 on Linux and Windows; an application created with `new` builds,
migrates and runs in CI.

## Sprint 5 — Application essentials

Status: done. Plan, decisions and task list: `docs/sprint-5-application-essentials.md`. Done: APP-00 (ADRs 0006 to 0011), APP-01 (security review, `docs/security.md`), APP-02 (nested validation), APP-03 (JWT authentication), APP-04 (authorization conventions), APP-05 (security defaults), APP-06 (cache prototype), APP-07 (events), APP-08 (sample and generators), APP-09 (second security review), APP-10 (documentation).

- Validation, authentication/authorization conventions, caching, events.
- Security review and integration tests before convenience APIs are declared stable.

Left for later:

- A security review by someone who did not write the code, before any API is declared stable or used in production.

## Sprint 6 — Background work

Status: in progress (JOB-01 to JOB-06 done). Database-backed job queue, queued event listeners, a scheduler and the
`queue:failed` and `queue:retry` commands. Plan:
`docs/sprint-6-background-work.md`.

## API status

No package is published and **no API is declared stable** (decision D5; the security review was not independent).
"Provisional" means intended to stay, but it may still change before the first preview. "Prototype" means its shape is
being tried out.

| Package | APIs | Status |
|---|---|---|
| `LaraSharp.Abstractions`, `LaraSharp.Hosting` | application builder | Provisional |
| `LaraSharp.Http` | error policy, `HttpException`, security defaults | Provisional |
| `LaraSharp.Routing` | resource routes, `AuthorizeResource`, route inspection | Provisional |
| `LaraSharp.Validation` | `FormRequest`, filter, limits | Provisional |
| `LaraSharp.Authentication` | JWT setup, fallback policy | Provisional |
| `LaraSharp.Events` | dispatcher and listeners | Provisional |
| `LaraSharp.Data` | `ConventionDbContext`, conventions | Provisional |
| `LaraSharp.Data.Prototypes` | `ModelSet`, pagination | Prototype |
| `LaraSharp.Cache.Prototypes` | `IAppCache`, `CacheKey` | Prototype |
| `LaraSharp.Queue.Prototypes` | jobs, handlers, registration | Prototype |
| `LaraSharp.Scheduler.Prototypes` | schedule, cron | Prototype |
| `larasharp` tool | commands and templates | Provisional |

## Later

- Queues/jobs, mail, storage, scheduler, frontend adapter/inertia-style integration, observability and deployment tooling.
- Commercial extensions may be explored separately; the core should remain independently useful.

## Readiness gates

Do not call the project production-ready until APIs are documented, supported scenarios are tested, upgrade compatibility is defined, security defaults have been reviewed, package/license metadata is complete, and a real example application has been maintained through upgrades.
