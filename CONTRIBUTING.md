# Contributing

Thanks for considering a contribution. The project is an early scaffold and its APIs may change; open an issue or discussion before substantial work.

## Before starting

1. Read `AGENTS.md`, `ARCHITECTURE.md`, and the relevant task in `docs/tasks/`.
2. Check existing issues and avoid overlapping changes.
3. Keep changes scoped to an approved task. Raise public API or architecture changes for discussion first.
4. Do not use a Laravel-derived name or imply affiliation in package, project, or marketing identity. `LaraSharp` is the approved working name; its trademark review is still open.

## Development setup

Install the .NET 10 SDK, then run:

```sh
dotnet restore LaraSharp.slnx
dotnet build LaraSharp.slnx --configuration Release --no-restore
dotnet test LaraSharp.slnx --configuration Release --no-build
dotnet run --project samples/LaraSharp.Web
```

New to the project? [docs/getting-started.md](docs/getting-started.md) walks through the command-line tool. If you change a command's name, description or usage, update `docs/cli-reference.md`: run the tests once with `LARASHARP_UPDATE_DOCS=1` and commit the result (a test fails when it is out of date).

## Change expectations

- Use idiomatic C# 14, nullable reference types, async APIs for I/O, and cancellation where applicable.
- Prefer platform APIs and keep optional integrations in their own packages.
- Add tests for changed behavior; integration-test framework/host boundaries.
- Update XML documentation for public APIs and update docs or sample code when user-visible behavior changes.
- Avoid unrelated formatting changes, new dependencies without justification, and breaking API changes without an explicit proposal.
- Never include secrets, credentials, generated `bin/` or `obj/` files, or unrelated user content.

## Pull requests

Include the problem, approach, affected modules, compatibility impact, and verification performed. Link the task/issue. State any checks that could not run and why. CI must pass before merge; maintainers decide when a change is ready.

## Conduct and licensing

Be respectful and constructive. A code of conduct and contribution-license policy should be selected before accepting outside contributions. See `LICENSE-RECOMMENDATION.md`; this note is not legal advice and does not itself grant rights.
