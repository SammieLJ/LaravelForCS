# FND-01 — Repository conventions and neutral identity

**Goal:** establish contributor and agent rules that prevent identity, scope, and quality drift.

**Scope:** `AGENTS.md`, `.gitignore`, `.editorconfig`, `CONTRIBUTING.md`, identity references in root docs.

**Requirements:** use `ProjectName` as a working placeholder in code and examples; describe an independent .NET framework; do not use Laravel-derived public names or imply affiliation. State that the final name is pending trademark review. Require task-level scope, tests, and docs. Ignore build output, IDE state, secrets, and environment files.

**Acceptance criteria:** a new contributor can find the working rules; placeholder usage is consistent; no license or production-readiness claim is implied; generated files and secrets are excluded.

**Verification:** inspect `git status --ignored`; search tracked content for prohibited public-facing naming; confirm no build artifacts are staged.

**Allowed paths:** root guidance/configuration and project documents only.
