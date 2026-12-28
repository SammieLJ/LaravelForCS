# Caching (prototype)

`LaraSharp.Cache` is a small layer over `HybridCache` (`Microsoft.Extensions.Caching.Hybrid`). It lives in the
`LaraSharp.Cache.Prototypes` namespace: it works and is tested, but it is still a prototype and its shape may change
(see the [API status](../ROADMAP.md#api-status)). See [ADR 0009](decisions/0009-caching.md).

```csharp
builder.Services.AddLaraSharpCache(builder.Configuration);

// in a handler or service
var posts = await cache.RememberAsync(
    "posts:latest",
    async token => await posts.LatestAsync(token),
    new CacheEntryOptions { Duration = TimeSpan.FromMinutes(1), Tags = ["posts"] });

await cache.ForgetTagAsync("posts");   // after a post changes
```

- `RememberAsync(key, factory, options)` returns the cached value or runs the factory **once**; concurrent callers wait
  for the same run. `ForgetAsync(key)` removes one entry, `ForgetTagAsync(tag)` every entry with the tag.
- Settings (`Cache` section): `KeyPrefix` (default empty; added to keys and tags) and `DefaultDurationSeconds` (default
  300). Invalid values stop the application at start-up.
- By default entries live in memory of the process. To share them between instances, add a distributed cache
  registration to the application (for example Redis); the framework ships no provider.
- Keys are limited to 512 characters without control characters. Tags must not contain `*` or `,`, and are prefixed
  like keys, so one application cannot clear another's entries.

## The rule: the caller belongs in the key

Never cache a value that depends on who is asking (a user's profile, a filtered list, a tenant's data) under a key that
does not contain the caller, because every other caller then receives it. Use `CacheKey.ForUser`:

```csharp
var key = CacheKey.ForUser(httpContext.User, "profile");   // user:{sub}:profile, or anonymous:profile
```

A signed-in user without a `sub` (or name identifier) claim throws instead of producing a shared key.
`CacheKey.Create(parts)` escapes `:` so that different parts never give the same key.

Cached values are not trusted input: cache results you computed, not request data you have not validated.

## In the sample

`samples/Blog` caches its post list for 30 seconds with the tag `posts`
([controller](../samples/Blog/Controllers/PostController.cs)) and clears it from an [event listener](events.md) when a
post changes. The list is the same for every caller who is allowed to see it, so the key has no user in it.
