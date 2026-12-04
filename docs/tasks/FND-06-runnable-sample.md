# FND-06 — Runnable sample application

**Goal:** give a first-time contributor a working proof that the framework bootstrap hosts HTTP.

**Scope:** `samples/ProjectName.Web/**`, README run instructions.

**Requirements:** use `ProjectNameApplication.Create(args)`; map `GET /`; return plain text `Hello from ProjectName!`; keep the example minimal and free of database setup. Make `Program` visible to the test assembly without changing runtime behavior.

**Acceptance criteria:** `dotnet run --project samples/ProjectName.Web` starts with standard ASP.NET Core output; requesting `/` returns 200 and the exact documented body; README instructions match observed behavior.

**Verification:** run the sample locally and make an HTTP request; run endpoint integration test.

**Allowed paths:** sample and README.
