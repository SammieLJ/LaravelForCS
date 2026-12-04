# ProjectName

> Working placeholder only. The product name is pending trademark review.

ProjectName is an independent, modular .NET web framework project exploring a productive, convention-friendly application experience on top of ASP.NET Core and Entity Framework Core. It is not affiliated with Laravel or its maintainers.

**Status:** foundation scaffold; not production-ready.  
**Target:** .NET 10 LTS / C# 14.  
**Data direction:** hybrid EF Core integration; the first sprint does not implement an ORM facade.

## Current proof of life

The sample uses the framework hosting entry point and maps `GET /`:

```csharp
using ProjectName.Hosting;

var app = ProjectNameApplication.Create(args);
app.MapGet("/", () => "Hello from ProjectName!");
app.Run();
```

Run it with `dotnet run --project samples/ProjectName.Web`. The root endpoint returns `Hello from ProjectName!`.

## Repository map

- `src/ProjectName.Abstractions` — stable contracts shared by framework modules.
- `src/ProjectName.Hosting` — ASP.NET Core integration and application bootstrap.
- `samples/ProjectName.Web` — minimal runnable example.
- `tests/ProjectName.Hosting.Tests` — hosting behavior tests.
- `docs/tasks` — ten implementation specifications for foundation sprint 1.
- `docs/decisions` — architecture decision records.

Future package boundaries are described in [ARCHITECTURE.md](ARCHITECTURE.md); packages will be created when their first implementation is ready.

## Build and run

Requires the .NET 10 SDK.

```sh
dotnet restore ProjectName.slnx
dotnet build ProjectName.slnx --configuration Release --no-restore
dotnet test ProjectName.slnx --configuration Release --no-build
dotnet run --project samples/ProjectName.Web
```

Then request `http://localhost:5000/` (or the address printed by ASP.NET Core). The integration test exercises the mapped endpoint through an in-memory test server.

## Project documents

- [Agent and contributor instructions](AGENTS.md)
- [Architecture](ARCHITECTURE.md)
- [Roadmap](ROADMAP.md)
- [Contributing](CONTRIBUTING.md)
- [License recommendation note](LICENSE-RECOMMENDATION.md)
- [Foundation sprint tasks](docs/tasks/README.md)

## Name and license

`ProjectName` is a neutral placeholder, not a final brand. Conduct trademark and package-name review before publishing. No license has been selected or granted by this scaffold; see `LICENSE-RECOMMENDATION.md` and obtain an appropriate legal review for the project's circumstances.
