# ADR 0005: route:list runs the application and reads a route dump

- **Status:** Proposed (needs approval by the project owner)
- **Date:** 2026-12-06

## Decision

`route:list` starts the target application with `dotnet run` and reads the routes the framework writes.

- `ProjectName.Hosting` registers a small hosted service. When the setting `ProjectName:RouteListFile`
  (environment variable `ProjectName__RouteListFile`) names a file, it waits for `ApplicationStarted`,
  writes the mapped route endpoints as JSON, and stops the application. Without the setting it does nothing.
- `ProjectName.Cli` sets that variable to a temporary file, runs the project with `--no-launch-profile` and
  `ASPNETCORE_URLS=http://127.0.0.1:0` (no port clash with a running copy), then prints a table or `--json`.
- The CLI keeps no dependency on framework packages; the protocol is the setting name and the JSON shape
  (`methods`, `pattern`, `name`, `handler`).

## Alternatives considered

- Static analysis of source: cannot see routes added by conventions or `MapResource`.
- Hooking the host build (as `dotnet ef` does): routes are mapped after `Build()`, so they would be missing.

## Consequences

- The application's startup code runs, including work done before `app.Run()` (the sample creates its SQLite
  database). Other hosted services also start. The command description says so.
- Only applications created with `ProjectNameApplication.CreateBuilder` work; others get an explanatory error.
- Middleware and endpoint filters are not listed yet; ASP.NET Core does not expose a simple list of them.
- `RouteInspection.ListRoutes` in `ProjectName.Routing` and the Hosting dump build the same data
  separately, because Hosting must not depend on Routing. Merge them if a shared package appears.
