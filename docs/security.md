# Security

Status: second review (APP-09 of Sprint 5), done by reading the code and writing tests that try to break the claims in
the checklist below. The same author wrote the code and reviewed it, so it is **not an independent review and not an
audit**. The framework is an early scaffold and is not production-ready. To report a vulnerability, see
[SECURITY.md](../SECURITY.md).

## 1. What the framework does today

- **Authentication and authorization:** JWT bearer validation with start-up checks of the settings; per-action policies
  for resources; applications made with `larasharp new` refuse anonymous requests by default.
- **Edge defaults:** security headers, HTTPS redirection and HSTS outside Development, rate limit, body size limit,
  CORS only for listed origins.
- **Validation:** `FormRequest` rules, also for nested objects and collections, run as an endpoint filter after
  `AuthorizeAsync`. A body that fails validation gets 422 with problem details.
- **Errors:** an unhandled exception returns 500 with a fixed title and no details; the exception is logged.
- **Routes and generated controllers:** `{id:int}` routes; declared fields only; at most 100 items.
- **Dependencies:** known vulnerabilities in direct and transitive packages fail the build (NuGet audit).

What it does **not** do: user accounts, passwords or token issuing; content security policy; audit logging; a rate
limit shared between instances; queued or retried events.

## 2. Threat model

**Assets:** the data behind the API, the application's secrets (connection strings, signing keys), availability.

**Who can send what:**

| Actor | Entry point | Can do today | Controlled by |
|---|---|---|---|
| Anyone on the network | HTTP routes of the application | Call routes marked anonymous; send any body, path and token | Authentication, fallback policy, security defaults |
| Authenticated user | Same routes | Act within the policies granted | Resource policies |
| Developer | `larasharp` tool, `dotnet run` | Generate code, run the application, run migrations | Their own machine; see findings 1 and 2 |
| Operator | Configuration, environment variables | Set any setting, including secrets and the connection string | Deployment practice |
| Dependency author | NuGet packages | Ship code that runs in the application | NuGet audit (finding 8) |

**Trust boundaries:** the request is untrusted (path, query, headers, body). Configuration is trusted: whoever can set it
already controls the application. A cached value or an event payload is not input from a client but is not trusted
either.

**Out of scope for now:** a denial-of-service defence beyond the defaults, multi-tenancy, data at rest encryption, audit
logging.

## 3. Findings and decisions

| # | Finding | Verdict | Decision | Evidence |
|---|---|---|---|---|
| 1 | The route list setting (`LaraSharp:RouteListFile`, used by `route:list`) is read from any configuration source and makes the application write a file and stop. | Hardening, not a vulnerability | **Accepted and documented.** Only someone who controls the process configuration can set it, and they already control the application. `route:list` runs the application in the Production environment, so restricting it to Development would break it. It is inert when the setting is absent. | `RouteListTests.WritesNothing_WhenTheSettingIsMissing` |
| 2 | The generated `appsettings.json` turned `Database:EnsureCreated` on, so it would apply in production. | Confirmed | **Fixed.** It is now set in `appsettings.Development.json` only; `Properties/launchSettings.json` makes `dotnet run` use Development. `route:list` (Production) no longer creates the database. Applies to `new`, `samples/Blog` and `samples/LaraSharp.Web`. | `NewCommandTests.CreatesTheDatabaseOnStartOnlyInDevelopment`, `BlogSampleTests` |
| 3 | Every generated route is anonymous. | Confirmed | **Decided (D2):** deny anonymous access by default for new code, with an explicit `AllowAnonymous()`. Built in APP-04 (`RequireAuthenticatedUserByDefault`, `AuthorizeResource`); applications made with `new` and `samples/Blog` deny anonymous access since APP-08. `samples/LaraSharp.Web`, the minimal example, stays open on purpose. | `AuthorizationTests`, `ApplicationTests`, `NewCommandTests`, CI end to end |
| 4 | Mass assignment and unbounded lists in generated controllers. | Not present | **Keep the pattern** (declared fields only, 100 items) and pin it with tests. | `SecurityTests.Store_IgnoresFieldsTheRequestDoesNotDeclare`, `SecurityTests.Index_ReturnsAtMost100Items` |
| 5 | Error responses could leak internals. | Not present | **Keep** and extend the tests: 500 without details (existing), 400 without the parser message, 422 without echoing the value. | `HttpBehaviorTests.Errors_AreReturnedAsProblemDetails`, `HttpBehaviorTests.MalformedBody_ReturnsBadRequest`, `SecurityTests.Store_RejectsTooLongNames_WithoutEchoingTheValue` |
| 6 | No transport or header defaults, no request size limit, no rate limit, no CORS policy. | Confirmed | **Fixed in APP-05**: `AddLaraSharpSecurityDefaults` (headers, https redirection and HSTS outside Development, rate limit, body size limit, CORS only when configured), see `docs/security-defaults.md`. Applications made with `new` and `samples/Blog` use them since APP-08. | `SecurityDefaultsTests` |
| 7 | Generated tests and samples write temporary SQLite files. | Low risk | **Accepted.** The files hold test data only and are deleted when the test ends. No secret is ever written; the connection strings contain no credentials. | `Test.template`, `SecurityTests` |
| 8 | Dependencies with known vulnerabilities. | Covered, now explicit | **Fixed.** `NuGetAudit` is on for direct and transitive packages at every severity, and warnings are errors, so CI fails on a known advisory. A new dependency (APP-03, APP-06) must pass it. | `Directory.Build.props` |
| 9 | Validation covers declared top-level properties only; nested objects and collections are not validated. | Confirmed (ADR 0003 limitation) | **Fixed in APP-02**: nested objects, collections and dictionaries are validated with depth, collection size and object count limits (`FormRequestOptions`); cycles are visited once; limit messages never echo values. | `RequestValidatorTests`, `HttpBehaviorTests` |
| 10 | A handler that takes a plain type instead of a `FormRequest` gets no validation or authorization from the filter. | By design | **Documented** in `docs/http-and-routing.md`: only `FormRequest` arguments are checked. | — |

### Second review (APP-09)

| # | Finding | Verdict | Decision | Evidence |
|---|---|---|---|---|
| 11 | The security headers were missing from 500 responses, because the exception handler clears headers. | Confirmed by a failing test | **Fixed:** headers are added when the response starts. | `SecurityReviewTests.Security_headers_survive_an_unhandled_exception` |
| 12 | 429 and 413 responses had no CORS headers, so a browser on an allowed origin could not read them. | Confirmed | **Fixed:** CORS runs before the limits. Preflight requests are answered by CORS and are not rate limited. | `SecurityReviewTests.Rejected_requests_from_an_allowed_origin_keep_cors_headers` |
| 13 | Requests rejected for size did not count against the rate limit. | Confirmed | **Fixed:** the limiter runs first. | `SecurityReviewTests.Oversized_requests_count_against_the_rate_limit` |
| 14 | The bearer challenge told the caller why a token was refused (and could repeat its audience or issuer). | Confirmed | **Fixed:** details are sent only in Development; they are still logged. | `JwtAuthenticationTests.The_challenge_explains_the_failure_only_in_development` |
| 15 | The Blog sample raised its event with the request's cancellation token, so a client leaving after the save could keep the cached list stale. | Confirmed by reading; pinned by a test added with the fix | **Fixed** in the sample. Application code should not pass the request token to work that follows a commit. | `CancellationTests` |
| 16 | A chunked body over the limit has no `Content-Length`. | Not present | The server refuses it with 413 in both environments. | `SecurityReviewTests.A_chunked_body_over_the_limit_is_refused` |
| 17 | A failing event listener turns an already saved change into a 500, and a client may retry. | By design (ADR 0010) | **Accepted and documented.** Listeners that must not fail the request should handle their own errors. | `docs/events.md` |
| 18 | The rate limit counts per process and per connection address; behind a proxy all clients share one address unless forwarded headers are configured. | Limitation | **Accepted and documented.** | `docs/security-defaults.md` |
| 19 | The development token scripts put the key in local process arguments (`openssl`) and print tokens. | Low risk, development only | **Accepted.** They are not part of any package. | `scripts/` |
| 20 | Generated tests replace authentication with a test scheme, so they do not check tokens or policies. | Limitation | **Accepted:** applications should add authorization tests as `tests/Blog.Tests/ApplicationTests.cs` does. | `Test.template` |

## 4. Rules for application code

- Treat everything in a request as untrusted. Declare the fields you accept in a `FormRequest`; copy them one by one.
- Return lists with a limit. Add paging before raising the default of 100.
- Keep secrets out of source control and logs: use user secrets or environment variables; never put a key or password in
  `appsettings.json`.
- Do not return `Exception.Message` or entity internals to the client; throw `HttpException` with a message that is safe
  to show.
- Do not rely on `EnsureCreated` outside development. Use migrations.
- Do not cache or publish an event payload containing data that belongs to one caller without keeping the caller in the
  key or the event ([caching](caching.md) describes `CacheKey.ForUser`).

## 5. Checklist of the second review (APP-09)

- [x] Every route is protected or explicitly anonymous; a test per resource route covers anonymous, authenticated without
      the policy, and with the policy. (`ApplicationTests`, `AuthorizationTests`; `samples/LaraSharp.Web` is open on purpose.)
- [x] 401 and 403 are problem details and reveal nothing about why, outside Development. (finding 14)
- [x] Token validation rejects expired, wrong audience, wrong issuer and wrong signature; start-up fails on a missing or
      weak key; no key in logs or responses. (`JwtAuthenticationTests`; CI logs contain throwaway test keys only.)
- [x] Security defaults are on in generated applications and each has a test. (`SecurityDefaultsTests`,
      `SecurityReviewTests`)
- [x] Nested validation has depth and size limits and does not loop on cycles.
- [x] Cache keys include the caller for caller-specific data (`CacheKey.ForUser`). This is a rule the API supports and
      cannot enforce.
- [x] Event listeners run with the caller's scope; a failing listener does not hide the others, and its details are not
      sent to the client.
- [x] No secret in the repository, in problem details or in generated files.
- [x] NuGet audit is clean in CI; new dependencies are justified in ADR 0007 and 0009.
- [x] Every public API of the packages is documented (required by the build) and has a status in the
      [roadmap](../ROADMAP.md#api-status).

Still recommended before calling anything production-ready: a review by someone who did not write the code.
