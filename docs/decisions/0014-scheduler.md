# ADR 0014: Scheduler

- **Status:** Accepted
- **Date:** 2026-12-29
- **Needed by:** JOB-05 (D5)

## Decision

`LaraSharp.Scheduler` only queues jobs at due times; the queue runs them.

- Schedules are defined in code, with five-field cron expressions read by `Cronos` (MIT). The time zone is UTC unless
  one is given.
- Each run is saved with a unique key of task name and due time, so several instances queue it once.
- Runs that fell due while no instance was running are skipped.

## Consequences

- One new third-party dependency, `Cronos`.
- The scheduler needs the queue. A run starts within the polling interval, not to the second.
