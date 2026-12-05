# ADR 0004: Data foundation on Entity Framework Core

- **Status:** Proposed (awaiting project owner approval)
- **Date:** 2026-12-05

## Decision

- Add `ProjectName.Data`, which depends on Entity Framework Core but on no database provider.
- Applications reference their provider and pass it to `AddProjectNameData`.
- SQLite and PostgreSQL are the tested providers.
- The model facade stays in a `Prototypes` namespace until it has been used in real applications.
- Generated resources use `AppDbContext` directly, not the prototype facade.

## Consequences

The framework adds no migration tooling of its own. Generated resources have integer keys and
return at most 100 items from their list action.
