# FND-09 — Architecture and dependency guardrails

**Goal:** document and begin enforcing module ownership and dependency direction.

**Scope:** `ARCHITECTURE.md`, `docs/decisions/**`, solution/project references; optional architecture tests only if a lightweight dependency is justified.

**Requirements:** Abstractions has no ASP.NET Core or EF Core dependency; Hosting composes ASP.NET Core with Abstractions; future data facade remains layered over EF Core and leaves direct EF APIs available. Feature packages remain optional and no cycles are allowed. Do not generate empty future modules.

**Acceptance criteria:** package responsibilities and dependency rules are written down; current project references comply; unresolved design choices are explicitly listed rather than silently decided.

**Verification:** inspect project references; consider automated graph checks when at least several feature packages exist.

**Allowed paths:** architecture docs, decision records, current `.csproj` files.
