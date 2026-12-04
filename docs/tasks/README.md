# Foundation sprint task specifications

These are ten implementation-ready tasks for the first foundation sprint. They are scoped to a solo developer or an AI-assisted contributor; work should be sequenced as noted and reviewed before merging. Task specs define the target even where this scaffold already provides an initial implementation.

| ID | Task | Dependency | Status in scaffold |
|---|---|---|---|
| FND-01 | Repository conventions and identity | — | Initial files present |
| FND-02 | .NET 10 solution and build policy | FND-01 | Implemented |
| FND-03 | Abstractions package boundary | FND-02 | Minimal marker present |
| FND-04 | Hosting bootstrap | FND-03 | Minimal API present |
| FND-05 | Framework service registration | FND-04 | Minimal marker present |
| FND-06 | Runnable web sample | FND-04 | Implemented |
| FND-07 | Hosting integration test | FND-06 | Implemented; verify restore/build |
| FND-08 | GitHub Actions CI | FND-02, FND-07 | Workflow present |
| FND-09 | Architecture and dependency guardrails | FND-02 | Docs present; automate later |
| FND-10 | First-run and contribution documentation | all | Initial docs present |

Detailed specifications are in the individual files in this directory.
