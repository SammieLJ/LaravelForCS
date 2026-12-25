# ADR 0010: Events

- **Status:** Accepted (owner confirmed on 2026-12-25; built in APP-07)
- **Date:** 2026-12-20
- **Needed by:** APP-07 (D4: an in-process dispatcher is enough)

## Decision

`LaraSharp.Events` provides an in-process `IEventDispatcher.DispatchAsync<TEvent>(event, cancellationToken)`. Listeners
are registered with `AddListener<TEvent, TListener>()` and resolved from the caller's scope.

- Listeners run in registration order. A failing listener does not stop the others; failures are collected and rethrown
  as one exception after all ran. The policy is tested, and changing it later is a breaking change.
- No queueing, persistence or retries. Delivery is not guaranteed if the process stops.
- No dependency on a mediator library.

## Consequences

- Work that must survive a restart needs a queue, which is outside this package.
