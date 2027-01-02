# LaraSharp

**Elegant web development for .NET.**

Build modern web applications with the simplicity of Laravel and the power of .NET.

> LaraSharp is the project's working name; the formal trademark review is still open.

LaraSharp is an independent, modular .NET web framework project exploring a productive, convention-friendly application experience on top of ASP.NET Core and Entity Framework Core. It is not affiliated with Laravel or its maintainers.

**Status:** early development; no package is published and no API is stable. Not production-ready.  
**Target:** .NET 10 LTS / C# 14.  
**Data direction:** EF Core stays in charge; a thin model facade exists as a prototype.

## Getting started

New here? [docs/getting-started.md](docs/getting-started.md) goes from installing the command-line tool to a running application with a database, a second resource, a migration and tests. The [CLI reference](docs/cli-reference.md) lists every command.

## Current proof of life

The sample serves `GET /` and a `/posts` resource with validation. Run it with `dotnet run --project samples/LaraSharp.Web`. It listens on `http://localhost:5199`; to use another port, append `--no-launch-profile -- --urls http://localhost:PORT`. [`samples/Blog`](samples/Blog/README.md) is a larger example made with the command-line tool, with authentication, authorization, caching and events. See [HTTP, routing, validation and generators](docs/http-and-routing.md).

## Repository map

- `src/LaraSharp.Abstractions` — stable contracts shared by framework modules.
- `src/LaraSharp.Hosting` — ASP.NET Core integration and application bootstrap.
- `src/LaraSharp.Http` — error response policy and [security defaults](docs/security-defaults.md).
- `src/LaraSharp.Routing` — resource routes and route inspection.
- `src/LaraSharp.Validation` — form requests (nested validation, policy checks).
- `src/LaraSharp.Authentication` — [JWT bearer validation and authorization defaults](docs/authentication.md).
- `src/LaraSharp.Cache` — [caching prototype](docs/caching.md) over HybridCache.
- `src/LaraSharp.Events` — [in-process events](docs/events.md).
- `src/LaraSharp.Queue` — job queue prototype, being built in [Sprint 6](docs/sprint-6-background-work.md).
- `src/LaraSharp.Scheduler` — queues jobs on a cron schedule (prototype).
- `src/LaraSharp.Cli` — command-line tool: generators, `new`, `route:list`, migration wrappers ([CLI](docs/cli.md)).
- `src/LaraSharp.Data` — [Entity Framework Core conventions](docs/data.md).
- `samples/LaraSharp.Web` — minimal runnable example.
- `samples/Blog` — CRUD example with two resources, made with the command-line tool.
- `tests/` — integration and generator tests.
- `docs/tasks` — ten implementation specifications for foundation sprint 1.
- `docs/decisions` — architecture decision records.

Future package boundaries are described in [ARCHITECTURE.md](ARCHITECTURE.md); packages will be created when their first implementation is ready.

## Build and run

Requires the .NET 10 SDK.

```sh
dotnet restore LaraSharp.slnx
dotnet build LaraSharp.slnx --configuration Release --no-restore
dotnet test LaraSharp.slnx --configuration Release --no-build
dotnet run --project samples/LaraSharp.Web
```

Then request `http://localhost:5000/` (or the address printed by ASP.NET Core). The integration test exercises the mapped endpoint through an in-memory test server.

## Project documents

- [Agent and contributor instructions](AGENTS.md)
- [Architecture](ARCHITECTURE.md)
- [Security review and rules](docs/security.md)
- [Authentication and authorization](docs/authentication.md)
- [Security defaults](docs/security-defaults.md)
- [Caching (prototype)](docs/caching.md)
- [Events](docs/events.md)
- [Roadmap](ROADMAP.md)
- [Contributing](CONTRIBUTING.md)
- [License recommendation note](LICENSE-RECOMMENDATION.md)
- [Foundation sprint tasks](docs/tasks/README.md)

## Name and license

`LaraSharp` is the approved working name, not yet cleared as a brand. Conduct trademark and package-name review before publishing. No license has been selected or granted by this scaffold; see `LICENSE-RECOMMENDATION.md` and obtain an appropriate legal review for the project's circumstances.
