# Sprint 5 — Application essentials

Status: proposal for review. Nothing here is built, and no ADR below is accepted yet (AGENTS.md: the project owner
approves architecture changes). The ROADMAP entry for this sprint reads: validation, authentication and authorization
conventions, caching, events; security review and integration tests before any convenience API is declared stable.

## 1. Starting point

What exists today (verified in the repository):

- **Validation:** `FormRequest` with data annotations and `Rules()`, applied as an endpoint filter. 422 with a problem
  details body, 403 when `AuthorizeAsync` returns false. **Limit (removed by APP-02):** nested objects and collections were not validated.
- **Authorization hook:** `FormRequest.AuthorizeAsync` defaults to `true`. Nothing else in the framework deals with
  authentication or authorization.
- **HTTP:** problem details and exception mapping (500 without details). No HTTPS redirection or HSTS, no security
  headers, no rate limiting, no CORS policy, no request size policy.
- **Data:** EF Core conventions (ADR 0004). **No** cache and **no** events.
- **Generated applications** (`new`, `make:resource`): every route is anonymous; `Database:EnsureCreated` is `true` in
  `appsettings.json`; the list action returns at most 100 items.

## 2. Decisions needed from the project owner

These change what gets built, so they come before APP-03 onwards.

| # | Question | Recommendation |
|---|---|---|
| D1 | Which kind of authentication first: JWT bearer (the app validates tokens from an identity provider), cookies, or ASP.NET Core Identity with its own user store? | JWT bearer validation only. The framework does not store users or passwords. Document how to add Identity or an external provider. |
| D2 | Should generated applications deny anonymous access by default (a fallback policy), with `AllowAnonymous()` to open a route? | Yes for new code, because it is the safer default. It changes what `new` produces; the existing samples keep working by opting in explicitly. |
| D3 | May the framework depend on `Microsoft.Extensions.Caching.Hybrid` and `Microsoft.AspNetCore.Authentication.JwtBearer`? | Yes. Both are Microsoft packages that replace code we would otherwise write. |
| D4 | Is an in-process event dispatcher enough for now (no queues until the "Later" items)? | Yes. Queued listeners wait for the queue work. |
| D5 | Which of the new APIs may be marked stable at the end of the sprint? | None until APP-09 passes. They ship in a `Prototypes` namespace or are labelled experimental, as the data facade is. |

## 3. Security review first (APP-01)

The review runs before the new features and is repeated at the end (APP-09). Findings so far, from reading the code,
to be confirmed or rejected in APP-01:

1. **Route dump setting.** `LaraSharp:RouteListFile` (used by `route:list`) is read from any configuration source and
   makes the application write a file and stop. Accidentally set in production it stops the application on start.
   Consider honouring it only from the environment variable, and document it.
2. **`EnsureCreated` in `appsettings.json`.** The generated `appsettings.json` enables it, so it would apply in production.
   Consider generating it into `appsettings.Development.json` instead.
3. **Anonymous by default.** All generated routes are public until D2 is decided.
4. **Mass assignment and paging.** Generated controllers copy named fields only and cap lists at 100 items. Keep this
   as the documented pattern, and add a test.
5. **Error responses.** Unhandled errors return no details (good). Check `BadHttpRequestException` titles and the
   validation messages for leaked internals.
6. **Missing transport and header defaults** (HTTPS redirection, HSTS, content type options, request size, rate limit).
7. **Generated test and sample code** use temporary SQLite files; check cleanup and that no secret is ever written.
8. **Dependencies.** List package versions and run the vulnerability check (`dotnet list package --vulnerable`) in CI.

Deliverable: `docs/security.md` with a short threat model (who can send what to which endpoint), the findings above with
a decision for each, and a checklist reused by APP-09.

## 4. Draft decision records

ADR 0006 (CLI as a tool, Accepted) and 0007 to 0010 (Proposed) are written as files in `docs/decisions/` (APP-00),
together with 0011 (project name). The text below is the original draft; the files are the source of truth.

### ADR 0007 (draft): Authentication

- Use ASP.NET Core authentication. A new `LaraSharp.Authentication` package adds `AddLaraSharpAuthentication()`,
  which configures JWT bearer validation from the `Authentication:Jwt` section (authority or signing key, audience,
  issuer). Missing or weak settings fail at start-up with a clear message; keys come from user secrets or the environment.
- No user store, password handling, token issuing or refresh tokens in the framework. A test helper issues tokens for tests.
- Depends on D1 and D3.

### ADR 0008 (draft): Authorization conventions

- Built on ASP.NET Core policies. `MapResource(...)` returns the route group; a new
  `AuthorizeResource("posts")` convention maps each action to a policy (`posts.index`, `posts.show`, `posts.store`,
  `posts.update`, `posts.destroy`), so one line secures a resource and each action can be granted separately.
- Optional fallback policy that requires an authenticated user (D2); `AllowAnonymous()` opens a route explicitly.
- `FormRequest.AuthorizeAsync` keeps working and gets a helper that calls `IAuthorizationService` (policy and
  resource-based checks, for example "only the owner may update").
- Failures: 401 when not authenticated, 403 when not allowed, both as problem details.

### ADR 0009 (draft): Caching

- A small `LaraSharp.Cache` package over `HybridCache` (memory, optionally a distributed provider behind it). It adds
  a key prefix, `RememberAsync(key, factory, options)` and tag-based invalidation, nothing more. It starts in a
  `Prototypes` namespace.
- Rule written into the docs and tested: never cache a response that depends on the caller without the caller (or a
  vary key) in the key. Cached values are not trusted input.
- No Redis or other provider package in the framework; applications add the provider they need.

### ADR 0010 (draft): Events

- `LaraSharp.Events`: in-process `IEventDispatcher.DispatchAsync<TEvent>(event, cancellationToken)`; listeners are
  registered with `AddListener<TEvent, TListener>()` and resolved from the caller's scope.
- Listeners run in registration order. A failing listener does not stop the others; failures are collected and
  rethrown as one exception after all ran (the policy is tested, and changing it later is a breaking change).
- No queueing, persistence or retries. Delivery is not guaranteed if the process stops.
- No dependency on a mediator library.

## 5. Tasks

Work is split so that each part can be reviewed and merged on its own. Same rules as before: scope, acceptance
criteria, tests, allowed paths, and CI green on Linux and Windows before merge.

| ID | Task | Depends on | Part |
|---|---|---|---|
| APP-00 | Write ADR 0006 (CLI as a tool) as a file; housekeeping from the Sprint 4 plan (**done**: ADRs 0006 to 0011) | — | A |
| APP-01 | Security review and `docs/security.md` | — | A |
| APP-02 | Validation: nested objects and collections | — | A |
| APP-03 | `LaraSharp.Authentication` (JWT bearer) | D1, D3, ADR 0007 | A |
| APP-04 | Authorization conventions (`AuthorizeResource`, fallback policy, `FormRequest` helper) | APP-03, D2, ADR 0008 | A |
| APP-05 | Security defaults: HTTPS/HSTS, headers, rate limiting, body size, optional CORS | APP-01 | A |
| APP-06 | `LaraSharp.Cache` prototype over HybridCache | D3, ADR 0009 | B |
| APP-07 | `LaraSharp.Events` in-process dispatcher | D4, ADR 0010 | B |
| APP-08 | Use it all in `samples/Blog`; generator and `new` changes decided in APP-01/04 | A, B | C |
| APP-09 | Security tests and second review; decide what may be called stable | all | C |
| APP-10 | Docs: security, authentication, caching, events; ROADMAP | all | C |

### APP-01 — Security review
**Scope:** `docs/security.md`, small fixes it calls for (for example findings 1 and 2).
**Requirements:** threat model; every finding in section 3 confirmed or rejected with a decision; checklist.
**Acceptance:** each decided finding has a test or a documented reason; `dotnet list package --vulnerable` runs in CI.

### APP-02 — Validation of nested objects and collections
**Scope:** `src/LaraSharp.Validation/**` and tests.
**Requirements:** validate nested objects and items of collections; error keys are paths in camelCase (`items[0].name`);
a depth limit and a collection size limit so a request cannot make validation expensive; cycles do not loop;
`IValidatableObject` and `Rules()` keep working; the ADR 0003 limitation is removed.
**Acceptance:** tests for nested, collection, cyclic and over-limit input; existing validation tests unchanged.
**Status:** implemented (`RequestValidator`, `FormRequestOptions`, `tests/LaraSharp.Validation.Tests`); verified by CI only.

### APP-03 — Authentication
**Status:** implemented (`LaraSharp.Authentication`, `tests/LaraSharp.Authentication.Tests`); verified by CI only.
**Scope:** new `src/LaraSharp.Authentication/**`, tests, `Directory.Packages.props`.
**Requirements:** as ADR 0007. The package depends on the ASP.NET Core shared framework and the JwtBearer package only.
**Acceptance:** valid token → 200, missing → 401, expired, wrong audience and wrong signature → 401; start-up fails with a
readable message for missing or too short keys; no secret in logs or problem details.

### APP-04 — Authorization conventions
**Status:** implemented (`ResourceAuthorization`, `RequireAuthenticatedUserByDefault`, `FormRequest.CheckPolicyAsync`, `AuthorizationTests`); verified by CI only.
**Scope:** `LaraSharp.Authentication` (or `LaraSharp.Authorization` if D1/ADR 0008 prefer a split), `LaraSharp.Routing`,
tests.
**Requirements:** as ADR 0008. Per-action policies, fallback policy, `FormRequest` helper, resource-based example.
**Acceptance:** an endpoint-by-endpoint test matrix (anonymous, authenticated without policy, with policy) for all five
resource routes; 401 and 403 bodies are problem details; `route:list` is not affected.

### APP-05 — Security defaults
**Status:** implemented (`SecurityDefaults`, `tests/LaraSharp.Http.Tests`, `docs/security-defaults.md`); verified by CI only.
**Scope:** `src/LaraSharp.Http/**` and tests.
**Requirements:** `AddLaraSharpSecurityDefaults()`: HTTPS redirection and HSTS outside development, `X-Content-Type-Options`
and other basic headers, the built-in rate limiter with a conservative default policy, a request body size limit, CORS only
when configured. Everything has a documented switch.
**Acceptance:** tests for headers, 429 after the limit, 413 for an oversized body, and no HSTS in development.

### APP-06 — Cache prototype
**Status:** implemented (`LaraSharp.Cache`, `tests/LaraSharp.Cache.Tests`, `docs/caching.md`); verified by CI only.
**Scope:** new `src/LaraSharp.Cache/**`, tests.
**Requirements:** as ADR 0009. Key prefix, `RememberAsync`, tags, expiry; cancellation flows through.
**Acceptance:** hit and miss, concurrent callers run the factory once, tag invalidation, expiry, and a test that
documents the caller-specific key rule. Marked as a prototype.

### APP-07 — Events
**Status:** implemented (`LaraSharp.Events`, `tests/LaraSharp.Events.Tests`, `docs/events.md`); verified by CI only.
**Scope:** new `src/LaraSharp.Events/**`, tests.
**Requirements:** as ADR 0010.
**Acceptance:** order of listeners, scoped services, cancellation, a failing listener does not stop others and the
aggregate exception carries all failures, no listener means no error.

### APP-08 — Sample and generators
**Status:** implemented (`samples/Blog`, `new` and `make:test` templates, `scripts/dev-token.*`); verified by CI only.
**Scope:** `samples/Blog`, `tests/Blog.Tests`, CLI templates only where APP-01/APP-04 decided.
**Requirements:** Blog gets JWT authentication with a policy per resource, a cached list with invalidation on change, and
an event listener. Generated applications follow the D2 decision. Template changes keep `BlogSampleTests` green.
**Acceptance:** Blog tests cover 401/403/200, cache invalidation and the event; the end-to-end CI job still passes.

### APP-09 — Security tests and second review
**Status:** implemented (findings 11 to 20 in `docs/security.md`, API status in the ROADMAP); self-review, verified by CI.
**Scope:** tests, `docs/security.md`.
**Requirements:** repeat the checklist against the new code; add the missing integration tests; decide for each new API
whether it stays a prototype. Nothing is called stable without a passed review.
**Acceptance:** checklist complete in `docs/security.md`; a list of APIs with their status in the ROADMAP.

### APP-10 — Documentation
**Status:** implemented (guides with sample walkthroughs, architecture and roadmap brought up to date).
**Scope:** `docs/`, README, ROADMAP, `docs/getting-started.md`.
**Requirements:** one short guide each for security defaults, authentication, authorization, caching and events, with a
runnable example from the sample; CLI reference stays generated.
**Acceptance:** getting started still works from a clean checkout; links resolve.

## 6. Order and size

- **Part A (APP-00 to APP-05):** security and validation. Largest and most important; APP-01, APP-02 and APP-05 can run
  without waiting for D1 to D3.
- **Part B (APP-06, APP-07):** cache and events. Independent of A and of each other.
- **Part C (APP-08 to APP-10):** integration, second review, docs. Only after A and B.

Suggested first pull request: this plan plus ADRs 0007 to 0010 as *Proposed* files, so you can answer D1 to D5 in the
review. Code starts with APP-01 and APP-02, which need no decision.

## 7. Exit criteria

Clean Release build and tests on .NET 10 on Linux and Windows; the security checklist complete; every new public API
documented and either marked as a prototype or explicitly approved as stable; `samples/Blog` shows authentication,
authorization, caching and events working together in CI; no secrets in the repository, logs or error responses.
