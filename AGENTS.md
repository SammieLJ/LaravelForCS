# Agent and contributor working agreement

## Project identity
- Use `ProjectName` as the neutral placeholder in namespaces, package IDs, examples, and repository text until a name has passed trademark review.
- Describe the product as an independent .NET web framework. Do not use Laravel in the public-facing project name, package IDs, badges, descriptions, or slogans, and do not imply affiliation.
- Treat this document and the architecture decision records as the source of truth. If a task conflicts with them, stop and explain the conflict before changing public APIs.

## Technical baseline
- Target .NET 10 (`net10.0`) and C# 14. Enable nullable reference types and implicit usings.
- Use ASP.NET Core, Microsoft.Extensions, and EF Core as infrastructure. Prefer thin, composable framework APIs over reimplementing mature platform capabilities.
- Preserve a hybrid data approach: a future ergonomic model/query facade over EF Core, while allowing direct `DbContext`, LINQ, transactions, and provider APIs.
- Keep modules independently consumable NuGet packages. Do not add a package/project until it has a concrete API or implementation.

## Change discipline
- Read `ARCHITECTURE.md`, the relevant `docs/tasks/` specification, and adjacent code before implementation.
- Keep changes inside the task's allowed modules. Do not change unrelated files or public API contracts without an explicit decision.
- Add or update tests for behavior, document public APIs and user-visible changes, and use clear, idiomatic C#.
- Avoid introducing dependencies without a concrete need. Prefer built-in .NET facilities.
- Never commit secrets, generated build output, or user data.

## Verification
- Before reporting completion, run the checks named in the task and report their exact outcome. If a tool or package feed is unavailable, state that precisely rather than claiming success.
- Foundation checks: `dotnet build ProjectName.slnx --configuration Release` and `dotnet test ProjectName.slnx --configuration Release`.
- Keep the sample runnable with `dotnet run --project samples/ProjectName.Web` and expose `GET /` returning a short text response.

## Collaboration and review
- Every implementation task must have a written scope, acceptance criteria, test scenarios, and allowed paths.
- Review public API shape, dependency direction, security implications, and compatibility before merging.
- Human project owner approves architectural changes, license selection, releases, and public naming.
