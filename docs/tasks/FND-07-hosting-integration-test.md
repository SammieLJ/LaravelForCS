# FND-07 — Hosting integration test

**Goal:** protect the first public bootstrap behavior with an in-memory end-to-end HTTP test.

**Scope:** `tests/ProjectName.Hosting.Tests/**`, test package versions.

**Requirements:** use `WebApplicationFactory<Program>` or an equivalent ASP.NET Core test host; issue a real in-memory GET to `/`; assert status 200 and exact response content. Keep tests deterministic and avoid external network/database dependencies.

**Acceptance criteria:** `dotnet test ProjectName.slnx` discovers and passes the test on .NET 10; failure output clearly indicates status/body mismatch; test dependencies are centrally versioned and private to tests.

**Verification:** clean restore, Release build, Release test. Confirm test works in Linux CI.

**Allowed paths:** test project and central package versions.
