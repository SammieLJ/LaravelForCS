# ADR 0001: Use ASP.NET Core and EF Core as platform foundations

- **Status:** Accepted for foundation work
- **Date:** 2026-12-04

## Context

The project wants a cohesive, productive application experience while remaining idiomatic and compatible with the .NET ecosystem. Reimplementing an HTTP server or database engine would be costly and risky.

## Decision

Target .NET 10 LTS. Use ASP.NET Core for HTTP hosting, routing, middleware, and DI integration. Use EF Core for persistence, leaving a future optional framework facade to add conventions and ergonomics. Preserve access to native platform APIs.

## Consequences

The framework's differentiation must come from consistent defaults, conventions, tooling, and integration quality. Platform major-version support will influence framework support policy. Abstractions stay free of web and persistence dependencies.
