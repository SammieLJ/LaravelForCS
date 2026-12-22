# ADR 0009: Caching

- **Status:** Accepted (owner approved continuing with APP-06 on 2026-12-22; built in APP-06)
- **Date:** 2026-12-20
- **Needed by:** APP-06 (D3: `Microsoft.Extensions.Caching.Hybrid` allowed)

## Decision

A small `LaraSharp.Cache` package over `HybridCache` (memory, optionally a distributed provider behind it). It adds a key
prefix, `RememberAsync(key, factory, options)` and tag-based invalidation, nothing more. It starts in a `Prototypes`
namespace and is not stable until reviewed in APP-09.

- Rule, written into the docs and tested: never cache a response that depends on the caller without the caller (or a
  vary key) in the key. Cached values are not trusted input.
- No Redis or other provider package in the framework; applications add the provider they need.

## As built

- `IAppCache` with `RememberAsync`, `ForgetAsync`, `ForgetTagAsync`; `CacheKey.Create` and `CacheKey.ForUser` build keys.
  Everything is in `LaraSharp.Cache.Prototypes`.
- Settings `Cache:KeyPrefix` and `Cache:DefaultDurationSeconds`, validated at start-up. Keys and tags are validated
  (length, control characters, no `*` or `,` in tags) and tags carry the prefix.
- The per-user rule is supported by `CacheKey.ForUser` and covered by a test.

## Consequences

- Cache stampede protection and serialization come from `HybridCache`, not from this package.
