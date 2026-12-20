# FND-02 — .NET 10 solution and build policy

**Goal:** create a deterministic, modular solution targeting .NET 10 LTS and C# 14.

**Scope:** `LaraSharp.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, initial project files.

**Requirements:** centralize target framework, language version, nullable/implicit usings, warning policy, deterministic and CI build settings. Centralize package versions for test packages. Keep solution folders aligned to physical `src/`, `samples/`, and `tests/` locations. Do not create empty feature projects.

**Acceptance criteria:** all projects target `net10.0`; Release build succeeds from a clean checkout after restore; package versions are declared centrally; new feature projects require a real implementation and tests.

**Verification:** `dotnet restore LaraSharp.slnx`; `dotnet build LaraSharp.slnx --configuration Release --no-restore`.

**Allowed paths:** solution and root build configuration; project files under approved solution folders.
