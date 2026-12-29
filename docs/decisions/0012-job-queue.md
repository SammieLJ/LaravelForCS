# ADR 0012: Job queue

- **Status:** Accepted
- **Date:** 2026-12-29
- **Needed by:** JOB-01 to JOB-03 (D1, D2, D3, D6)

## Decision

`LaraSharp.Queue` keeps jobs in tables of the application's own database through EF Core. The application adds them to
its model with `modelBuilder.AddLaraSharpQueue()`, so its migrations create them.

- `IJobQueue.Add` puts a job in the caller's `DbContext`; it is saved with the caller's changes. `DispatchAsync` saves
  a job at once, in a separate scope.
- A job is data (a name and JSON made with `System.Text.Json`). Only registered names are accepted. Type names are
  never read from the database.
- A worker claims a job with a conditional update that sets a lease. An expired lease makes the job available again.
  The attempt is counted when the job is claimed, so a job that kills the process cannot repeat for ever.
- Delivery is **at least once**. Default: 3 attempts with growing delays; then the job moves to a failed state with the
  error type and a shortened message.
- A handler's time limit is shorter than the lease.

## Alternatives

- **Hangfire adapter:** mature, with a dashboard, but LGPLv3 or commercial, and it brings its own storage and model.
- **Broker (for example RabbitMQ, or MassTransit):** more throughput, but another server, and MassTransit v9 is
  commercial.

## Consequences

- We own locking, retries and cleanup, and must test them on both providers.
- Handlers must be safe to repeat. Exactly-once delivery is not promised.
- `IJobQueue` is the seam for another driver later.
