# Sprint 6 — Background work

Status: approved by the project owner on 2026-12-29 (D1 to D6, with `queue:failed` and `queue:retry` added). Nothing
here is built yet. The ROADMAP lists queues/jobs, mail, storage and scheduler under "Later". This
sprint takes queues and the scheduler; mail and storage come after, because sending mail properly needs a queue.

## 1. Starting point

- Events (ADR 0010) run in process: no queue, persistence or retries. The caller waits, and work is lost if the
  process stops.
- Data access is EF Core (ADR 0004), tested with SQLite and PostgreSQL in CI.
- There is nothing for background or scheduled work.

## 2. Goal

A request can hand work to the application to run later; the work survives a restart, is retried when it fails, and can
also be started on a schedule. It needs no server besides the database the application already has.

```csharp
public sealed record SendWelcomeMail(int UserId);

public sealed class SendWelcomeMailHandler : IJobHandler<SendWelcomeMail>
{
    public Task HandleAsync(SendWelcomeMail job, CancellationToken cancellationToken) => Task.CompletedTask;
}

builder.Services.AddLaraSharpQueue<AppDbContext>(builder.Configuration)
    .AddJob<SendWelcomeMail, SendWelcomeMailHandler>("send-welcome-mail");

queue.Add(new SendWelcomeMail(user.Id));       // saved together with your own changes
await db.SaveChangesAsync(cancellationToken);

builder.Services.AddSchedule(schedule => schedule.Job(new PruneDrafts()).Cron("0 3 * * *"));
```

The names are a sketch and may change while building.

## 3. Decisions of the project owner

All accepted as recommended, with one addition to D4.

| # | Question | Decision |
|---|---|---|
| D1 | Where are jobs kept: our own tables through EF Core, an adapter over Hangfire, or a message broker? | Our own small database queue. No new server and no licence question. Hangfire core is LGPLv3 or commercial, and MassTransit moved to a commercial licence with v9. |
| D2 | Must a job be saved in the same transaction as the application's data? | Yes, with `queue.Add` on the application's `DbContext`. `DispatchAsync` saves at once, for work that has no data change. |
| D3 | What does the queue promise? | At least once, so handlers must be safe to repeat. 3 attempts by default with growing delays, then the job is kept as failed. |
| D4 | Where does the worker run? | Inside the application as a hosted service, switchable by setting. A separate worker is the same application with the worker on. No `queue:work` command in this sprint; `queue:failed` and `queue:retry` are included. |
| D5 | Include a scheduler, and may we depend on `Cronos` (MIT, from the Hangfire authors) for cron expressions? | Yes to both. Writing a cron parser with correct daylight saving handling is not worth it. |
| D6 | New packages and stability | `LaraSharp.Queue` and `LaraSharp.Scheduler`, both prototypes until the sprint's review. |

## 4. Tasks

| ID | Task | Depends on | Part |
|---|---|---|---|
| JOB-00 | This plan and ADRs 0012 to 0014 | — | A |
| JOB-01 | Job contract, registration by name, serialization | D1, D3, D6 | A |
| JOB-02 | Job tables, enqueue and claiming, on SQLite and PostgreSQL | JOB-01, D2 | A |
| JOB-03 | Worker: retries, timeout, failed jobs, shutdown | JOB-02, D4 | A |
| JOB-04 | Queued event listeners | JOB-03 | B |
| JOB-05 | Scheduler | JOB-03, D5 | B |
| JOB-06 | Commands `queue:failed` and `queue:retry` | JOB-03 | B |
| JOB-07 | `samples/Blog`, `make:job`, templates | JOB-04, JOB-05, JOB-06 | C |
| JOB-08 | Security tests and review | JOB-07 | C |
| JOB-09 | Documentation and ROADMAP | all | C |

One pull request per task, as in Sprint 5.

### Acceptance

- **JOB-01** (implemented; registration is `services.AddJob<TJob, THandler>("name")`): a payload is turned back into a job only through a registered name. Unknown names and bad payloads fail
  the job without creating any other type. Payload size is limited.
- **JOB-02** (implemented; `AddLaraSharpQueue<TContext>` and `modelBuilder.AddLaraSharpQueue()`): two workers on the same database never hold the same job at the same time (tested on both providers).
  Rolling back the application's changes also removes the job.
- **JOB-03** (implemented; one job at a time per application, settings in the `Queue` section): tests cover retry and delay, the last failure, a handler that runs too long, a worker that stops during a
  job, and a job left behind by a crashed process. Time is controlled with `TimeProvider`, without sleeping in tests.
- **JOB-04** (implemented; `AddQueuedListener<TEvent, TListener>("name")`): a queued listener runs after the request, from the database; in-process listeners behave as before.
- **JOB-05** (implemented; `AddSchedule<TContext>` and `modelBuilder.AddLaraSharpScheduler()`): a due task is queued once, also with two application instances. Time zone and daylight saving are tested.
- **JOB-06** (implemented; `--environment` was added to choose the configuration): `queue:failed` lists id, job name, attempts, time and error; `queue:retry <id>` and `queue:retry all` make
  failed jobs available again with a fresh attempt count. An unknown id is an error. Neither command starts the worker
  or serves requests. Tested end to end on Linux and Windows.
- **JOB-07:** Blog queues real work from an event, and `BlogSampleTests` stays green.
- **JOB-08:** `docs/security.md` covers payload handling, what is stored about failures and who can write to the job
  tables.
- **JOB-09:** a guide for queues and scheduling; links resolve.

## 5. Risks

- **Running a job twice.** A crash after the work but before the job is removed repeats it. Documented, not hidden.
- **SQLite under load.** It allows one writer at a time. It is fine for development and small applications;
  PostgreSQL is the choice for several workers.
- **Stored data.** Payloads and error messages are plain text in the database. Jobs should carry identifiers, never
  secrets.
- **Polling.** The worker asks the database at an interval (default 1 second), so a job may start that much later.
- **Scope.** A database queue can grow without end. Priorities, several named queues, batches, chains, a dashboard and
  broker drivers are left out on purpose.

## 6. Not in this sprint

Mail, storage, the items under "Risks: scope", a `queue:work` command, and the independent security
review that is still open from Sprint 5.

## 7. Exit criteria

Clean Release build and tests on .NET 10 on Linux and Windows; queue tests on SQLite and PostgreSQL; `samples/Blog`
shows a queued listener and a scheduled job in CI; new APIs documented and marked as prototypes.
