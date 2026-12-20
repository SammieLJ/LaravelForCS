# ADR 0009: Caching

- **Status:** Proposed
- **Date:** 2026-12-20
- **Needed by:** APP-06 (D3: `Microsoft.Extensions.Caching.Hybrid` allowed)

## Decision

A small `LaraSharp.Cache` package over `HybridCache` (memory, optionally a distributed provider behind it). It adds a key
prefix, `RememberAsync(key, factory, options)` and tag-based invalidation, nothing more. It starts in a `Prototypes`
namespace and is not stable until reviewed in APP-09.

- Rule, written into the docs and tested: never cache a response that depends on the caller without the caller (or a
  vary key) in the key. Cached values are not trusted input.
- No Redis or other provider package in the framework; applications add the provider they need.

## Consequences

- Cache stampede protection and serialization come from `HybridCache`, not from this package.
