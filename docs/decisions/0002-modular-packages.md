# ADR 0002: Build modular packages only when implemented

- **Status:** Accepted for foundation work
- **Date:** 2026-12-04

## Context

The intended framework has optional areas such as ORM, authentication, queues, and storage. Creating many empty projects up front adds maintenance without usable boundaries.

## Decision

Use a monorepo with independent package boundaries, but create projects when each module has a concrete implementation, tests, and a clear dependency contract. Begin with Abstractions and Hosting plus a sample and tests.

## Consequences

The initial solution stays small. The architecture document records planned boundaries; future additions must follow dependency direction and avoid cycles.
