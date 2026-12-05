# Architecture

**Status:** initial proposal. Public APIs remain provisional until the framework reaches its first preview.

## Product direction

Build an independent, idiomatic .NET framework that offers cohesive conventions and a low-friction developer experience while preserving access to ASP.NET Core and EF Core. The goal is not a port or clone of another framework. Framework value should come from coherent defaults, discoverable APIs, scaffolding, documentation, and tested integration.

## Runtime and language

- .NET 10 LTS, `net10.0`, C# 14.
- ASP.NET Core 10 is the HTTP host and routing/middleware foundation.
- Microsoft.Extensions provides hosting, DI, configuration, and logging integration.
- EF Core 10 owns query translation, tracking, transactions, provider integration, and migrations.
- PostgreSQL and SQLite are intended initial database providers; neither is part of the current foundation slice.

## Dependency direction

```text
Application / generated project
        ├── ProjectName.Hosting ──> ProjectName.Abstractions
        ├── ProjectName.Http ─────> ASP.NET Core + Abstractions
        ├── ProjectName.Database -> EF Core + Abstractions
        └── optional feature packages (Auth, Cache, Queue, ...)

Microsoft.Extensions + ASP.NET Core + EF Core are platform foundations,
not dependencies of the neutral Abstractions package.
```

Keep `ProjectName.Abstractions` free of ASP.NET Core and EF Core references. Hosting may depend on ASP.NET Core shared framework. Feature packages should depend only on the abstractions and platform packages they use. Avoid cycles; use Microsoft.Extensions DI and options as composition mechanisms rather than service-locator access.

## Planned package boundaries

| Package | Responsibility | Initial dependency rule |
|---|---|---|
| `ProjectName.Abstractions` | Cross-module contracts and minimal shared primitives | No ASP.NET Core or EF Core |
| `ProjectName.Hosting` | Application bootstrap, framework service registration, host defaults | ASP.NET Core shared framework + Abstractions |
| `ProjectName.Http` | HTTP conventions, response helpers, exception handling, middleware | ASP.NET Core + Abstractions |
| `ProjectName.Routing` | Framework route conventions/builders layered over endpoint routing | HTTP + ASP.NET Core |
| `ProjectName.Database` | EF Core registration, connection/configuration conventions | EF Core + Abstractions |
| `ProjectName.Orm` | Optional ergonomic model/query facade over EF Core | Database + EF Core; raw EF APIs remain available |
| `ProjectName.Migrations` | Migration/seeding orchestration and developer workflows | Database + EF Core |
| `ProjectName.Validation` | Validation conventions and request integration | Abstractions; optional adapters |
| `ProjectName.Authentication` / `Authorization` | Authentication defaults and policy conventions | ASP.NET Core security packages |
| `ProjectName.Cache`, `Queue`, `Events`, `Mail`, `Storage`, `Scheduler` | Optional infrastructure integrations | Each provider/feature isolated |
| `ProjectName.Cli` | Project creation and developer commands | Command layer; no runtime dependency on optional providers |

Each package is created only when it contains a useful implementation and tests. Avoid a single mandatory meta-package; a later convenience package may compose defaults without hiding package-level control.

## ORM strategy

The framework will not implement a database engine. A future Eloquent-inspired facade must be a thin, strongly typed layer over EF Core, not a replacement for it. It must preserve access to a normal `DbContext`, LINQ, transactions, migrations, and provider-specific functionality. Start with a small API proposal and benchmark/compatibility tests before committing to model base classes or static Active Record APIs.

## Current vertical slice

`ProjectName.Hosting` exposes `CreateBuilder` and `Create`, based on the standard `WebApplication`. HTTP error handling, resource routing, form requests and a resource generator are provisional additions; see `docs/decisions/0003-http-routing-validation-cli.md`. Data conventions are described in `docs/decisions/0004-data-foundation.md`.

## Quality attributes

- Explicit, minimal public API; nullable enabled.
- Async-first APIs where I/O is involved; cancellation tokens flow through framework-owned I/O.
- Secure defaults; framework behavior must not imply security that has not been implemented and tested.
- Unit and integration coverage for public behavior; architecture checks as module count grows.
- Deterministic builds and CI on supported .NET 10 SDKs.
- Documentation and samples evolve with public API changes.

## Decisions to revisit

1. Namespace/package prefix after trademark and ecosystem review.
2. License after contributor policy and dependency audit.
3. Whether a distinct `Http` package is justified or hosting should own the initial HTTP helpers.
4. ORM public API after prototypes and user feedback.
5. CLI name and command implementation after name review.

See `docs/decisions/` for the recorded baseline decisions.
