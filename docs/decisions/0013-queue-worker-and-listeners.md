# ADR 0013: Queue worker and queued listeners

- **Status:** Accepted
- **Date:** 2026-12-29
- **Needed by:** JOB-03, JOB-04 (D4), JOB-06

## Decision

- The worker is a hosted service in the application, controlled by `Queue:Worker:Enabled`. A separate worker process is
  the same application with the worker enabled and the others disabled.
- Each job runs in its own dependency injection scope. The queue's bookkeeping uses a different scope, so a failed
  handler's unsaved changes are never written by the queue.
- On shutdown the handler's token is cancelled and the job becomes available again.
- `AddQueuedListener<TEvent, TListener>(name)` is provided by `LaraSharp.Queue`: dispatching the event saves a job for
  that listener at once. `LaraSharp.Events` does not depend on the queue, and ADR 0010 stays as it is for in-process
  listeners.
- `larasharp queue:failed` and `queue:retry` work like `route:list` (ADR 0005): they run the application, which does
  the one operation and stops without starting the worker or serving requests. The request is read only from an
  environment variable that the tool sets.
- There is no `queue:work` command for now.

## Consequences

- A queued listener is not part of the transaction of the data change that came before the event. When it must be, the
  application calls `queue.Add` before `SaveChanges`.
- The event must be serializable.
- The two commands use the database the application is configured for, and run its start-up code.
- A separate worker still runs a web application; a slimmer worker host can come later.
