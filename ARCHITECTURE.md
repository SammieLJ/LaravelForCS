# Architecture

**Status:** the packages marked below exist; the rest is a proposal. No API is stable yet, see the
[API status](ROADMAP.md#api-status).

## Product direction

Build an independent, idiomatic .NET framework that offers cohesive conventions and a low-friction developer experience while preserving access to ASP.NET Core and EF Core. The goal is not a port or clone of another framework. Framework value should come from coherent defaults, discoverable APIs, scaffolding, documentation, and tested integration.

## Runtime and language

- .NET 10 LTS, `net10.0`, C# 14.
- ASP.NET Core 10 is the HTTP host and routing/middleware foundation.
- Microsoft.Extensions provides hosting, DI, configuration, and logging integration.
- EF Core 10 owns query translation, tracking, transactions, provider integration, and migrations.
- SQLite and PostgreSQL are the initial database providers, both tested in CI. Applications choose and reference the provider.

## Dependency direction

```text
Application / generated project
        ├── LaraSharp.Hosting ────────> LaraSharp.Abstractions
        ├── LaraSharp.Routing ────────> LaraSharp.Validation
        ├── LaraSharp.Data ───────────> EF Core
        ├── LaraSharp.Http, Authentication, Cache, Events      (independent of each other)
        ├── LaraSharp.Queue ──────────> LaraSharp.Events, EF Core
        └── LaraSharp.Scheduler ──────> LaraSharp.Queue

Microsoft.Extensions + ASP.NET Core + EF Core are platform foundations,
not dependencies of the neutral Abstractions package.
```

Keep `LaraSharp.Abstractions` free of ASP.NET Core and EF Core references. Hosting may depend on ASP.NET Core shared framework. Feature packages should depend only on the abstractions and platform packages they use. Avoid cycles; use Microsoft.Extensions DI and options as composition mechanisms rather than service-locator access.

## Planned package boundaries

| Package | Responsibility | Dependency rule | Exists |
|---|---|---|---|
| `LaraSharp.Abstractions` | Cross-module contracts and minimal shared primitives | No ASP.NET Core or EF Core | yes |
| `LaraSharp.Hosting` | Application bootstrap, framework service registration, host defaults | ASP.NET Core shared framework + Abstractions | yes |
| `LaraSharp.Http` | Error responses and security defaults | ASP.NET Core | yes |
| `LaraSharp.Routing` | Resource routes, resource authorization, route inspection | ASP.NET Core + Validation | yes |
| `LaraSharp.Validation` | Form requests and request validation | ASP.NET Core | yes |
| `LaraSharp.Authentication` | JWT bearer validation and authorization defaults | ASP.NET Core security packages | yes |
| `LaraSharp.Data` | EF Core registration and conventions, model facade prototype; raw EF APIs remain available | EF Core | yes |
| `LaraSharp.Cache` | Caching prototype over HybridCache | ASP.NET Core + HybridCache | yes |
| `LaraSharp.Events` | In-process events | ASP.NET Core shared framework | yes |
| `LaraSharp.Cli` | Project creation and developer commands, including migration wrappers | No runtime dependency on optional providers | yes |
| `LaraSharp.Queue` | Database job queue (prototype, in progress) | ASP.NET Core shared framework + EF Core | partly |
| `LaraSharp.Scheduler` | Queues jobs on a cron schedule (prototype) | Queue + Cronos | yes |
| `LaraSharp.Mail`, `Storage` | Optional infrastructure integrations | Each provider/feature isolated | no |

Each package is created only when it contains a useful implementation and tests. Avoid a single mandatory meta-package; a later convenience package may compose defaults without hiding package-level control.

## ORM strategy

The framework will not implement a database engine. A future Eloquent-inspired facade must be a thin, strongly typed layer over EF Core, not a replacement for it. It must preserve access to a normal `DbContext`, LINQ, transactions, migrations, and provider-specific functionality. Start with a small API proposal and benchmark/compatibility tests before committing to model base classes or static Active Record APIs.

## Current vertical slice

`LaraSharp.Hosting` exposes `CreateBuilder` and `Create`, based on the standard `WebApplication`. HTTP error handling, resource routing and form requests are provisional additions; see `docs/decisions/0003-http-routing-validation-cli.md`. Authentication, authorization, caching and events are described in ADRs 0007 to 0010. Data conventions are described in `docs/decisions/0004-data-foundation.md`.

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
5. The command name `larasharp` after the trademark review.

See `docs/decisions/` for the recorded baseline decisions.
