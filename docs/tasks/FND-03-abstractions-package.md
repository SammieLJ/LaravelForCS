# FND-03 — Abstractions package boundary

**Goal:** create the smallest shared contract assembly without coupling it to web hosting or persistence.

**Scope:** `src/ProjectName.Abstractions/**` and its package metadata.

**Requirements:** target `net10.0`; enable nullable reference types; expose only contracts with immediate consumers. Do not reference ASP.NET Core, EF Core, or implementation packages. Add XML documentation for public members. Do not create speculative service locator, custom DI container, or broad base-model API.

**Acceptance criteria:** the package builds independently; its dependency list is framework-only; the current framework service marker can be resolved by hosting without reverse dependency.

**Verification:** build the project in isolation; inspect the project graph; add unit tests only if behavior is introduced.

**Allowed paths:** `src/ProjectName.Abstractions/**`, relevant architecture docs.
