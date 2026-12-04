# FND-04 — ASP.NET Core hosting bootstrap

**Goal:** expose a small, predictable factory that creates a standard ASP.NET Core application with framework defaults.

**Scope:** `src/ProjectName.Hosting/**`.

**Requirements:** implement `ProjectNameApplication.Create(string[] args)` and return `WebApplication`. Register framework services before build. Preserve native ASP.NET Core extension points and endpoint mapping. Validate null arguments. Avoid a custom server, custom DI container, or custom routing DSL in this task.

**Acceptance criteria:** sample can map a native endpoint and start; callers retain normal ASP.NET Core services and middleware; public method has XML documentation; Hosting references Abstractions and ASP.NET Core, not future feature packages.

**Verification:** build solution; smoke-run sample; integration test an HTTP request.

**Allowed paths:** Hosting project and tests/sample files needed to prove behavior.
