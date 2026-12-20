# ADR 0003: Add HTTP, routing, validation and CLI packages

- **Status:** Accepted
- **Date:** 2026-12-05

## Decision

Add `ProjectName.Http`, `ProjectName.Routing`, `ProjectName.Validation` and `ProjectName.Cli`.

- Validation references the ASP.NET Core shared framework, because it runs as an endpoint filter.
  This changes the earlier "Abstractions; optional adapters" rule.
- Routing references Validation so that resources apply form request rules.
- Validation uses built-in data annotations. No third-party dependency is added.
- The CLI has no runtime dependency on other framework packages.

## Consequences

Resource actions are limited to integer identifiers and one input type. Nested objects, collection items and
dictionary values are validated since Sprint 5 (APP-02), within depth and size limits. Generated resources use an in-memory store until the data foundation sprint.
