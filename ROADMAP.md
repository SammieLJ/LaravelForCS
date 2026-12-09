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

Status: in progress. Plan and task list: `docs/sprint-4-developer-tooling.md`.

Done:

- CLI command framework with `list` and `--help`, packaged as a .NET tool and installed in CI on Linux and Windows.
- `route:list` (ADR 0005): runs the application and reads a route dump.
- Generators `make:resource`, `make:model`, `make:request`, `make:controller` and `make:test`.
- `make:migration` and `migrate` as wrappers over `dotnet ef`. Not yet tried against a real `dotnet ef`;
  the tests use a fake process runner.

Still open:

- Project template and `new` command (DEV-06).
- Sample CRUD application created with the CLI (DEV-07).
- Onboarding guide and CI for the whole CLI on Linux and Windows (DEV-08).
- Command and tool name: the tool is called `projectname` until the project name is decided.

## Sprint 5 — Application essentials

- Validation, authentication/authorization conventions, caching, events.
- Security review and integration tests before convenience APIs are declared stable.

## Later

- Queues/jobs, mail, storage, scheduler, frontend adapter/inertia-style integration, observability and deployment tooling.
- Commercial extensions may be explored separately; the core should remain independently useful.

## Readiness gates

Do not call the project production-ready until APIs are documented, supported scenarios are tested, upgrade compatibility is defined, security defaults have been reviewed, package/license metadata is complete, and a real example application has been maintained through upgrades.
