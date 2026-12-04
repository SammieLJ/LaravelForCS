# FND-08 — GitHub Actions CI

**Goal:** validate restore, Release build, and tests on pushes and pull requests.

**Scope:** `.github/workflows/ci.yml`.

**Requirements:** run on GitHub-hosted Ubuntu; install .NET 10; use least required workflow permissions (`contents: read`); restore, build with `--no-restore`, test with `--no-build`; retain TRX output even on failures. Do not publish packages or deploy.

**Acceptance criteria:** workflow YAML parses; a GitHub run succeeds on a clean branch; test artifact upload tolerates no result files; no secrets are required.

**Verification:** inspect workflow syntax and confirm commands match local solution commands; validate with a workflow linter if available.

**Allowed paths:** `.github/workflows/**`.
