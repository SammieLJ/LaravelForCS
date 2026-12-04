# FND-05 — Framework service registration

**Goal:** define the stable composition point for framework-owned DI registrations.

**Scope:** Hosting service-registration API and Abstractions contracts.

**Requirements:** add a fluent registration method to `IServiceCollection`; make repeated registration behavior explicit and safe; register only a framework marker or actual foundation services. Keep ownership in the hosting/composition layer. Do not resolve services from a global service locator.

**Acceptance criteria:** null service collections fail with a clear argument exception; the extension returns the same collection; a test can resolve the marker after registration; lifetimes are documented.

**Verification:** unit test identity/registration behavior and build with warnings treated as errors.

**Allowed paths:** `src/ProjectName.Hosting/**`, `src/ProjectName.Abstractions/**`, hosting tests.
