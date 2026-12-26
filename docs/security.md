# Security

Status: first review (APP-01 of Sprint 5), written from reading the code and running the tests. It is not an audit. The
framework is an early scaffold and is not production-ready. A second review (APP-09) repeats the checklist at the end of
Sprint 5, after authentication, authorization and the security defaults exist. To report a vulnerability, see
[SECURITY.md](../SECURITY.md).

## 1. What the framework does today

- **Validation:** `FormRequest` rules run as an endpoint filter. `AuthorizeAsync` runs before validation, so an unauthorized
  caller gets 403 and learns nothing about the rules. A body that fails validation gets 422 with problem details.
- **Errors:** an unhandled exception returns 500 with a fixed title and no details; the exception is logged. A malformed
  body returns 400 with a fixed title, without the parser's message.
- **Routes:** resource routes use the `{id:int}` constraint, so other values never reach a controller.
- **Generated controllers:** copy the declared fields only (the client cannot choose the key) and return at most 100 items.
- **Dependencies:** known vulnerabilities in direct and transitive packages fail the build (NuGet audit, warnings are errors).

What it does **not** do yet: authentication, authorization, HTTPS redirection or HSTS, security headers, rate limiting,
request size policy, CORS. Every generated route is anonymous. These are Sprint 5 (APP-03 to APP-05).

## 2. Threat model

**Assets:** the data behind the API, the application's secrets (connection strings, signing keys), availability.

**Who can send what:**

| Actor | Entry point | Can do today | Controlled by |
|---|---|---|---|
| Anyone on the network | HTTP routes of the application | Call every route anonymously; send any body and path | APP-03, APP-04, APP-05 |
| Authenticated user (later) | Same routes | Act within the policies granted | APP-04 |
| Developer | `larasharp` tool, `dotnet run` | Generate code, run the application, run migrations | Their own machine; see findings 1 and 2 |
| Operator | Configuration, environment variables | Set any setting, including secrets and the connection string | Deployment practice |
| Dependency author | NuGet packages | Ship code that runs in the application | NuGet audit (finding 8) |

**Trust boundaries:** the request is untrusted (path, query, headers, body). Configuration is trusted: whoever can set it
already controls the application. A cached value or an event payload is not input from a client but is not trusted
either (relevant from APP-06 and APP-07).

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

## 4. Rules for application code

- Treat everything in a request as untrusted. Declare the fields you accept in a `FormRequest`; copy them one by one.
- Return lists with a limit. Add paging before raising the default of 100.
- Keep secrets out of source control and logs: use user secrets or environment variables; never put a key or password in
  `appsettings.json`.
- Do not return `Exception.Message` or entity internals to the client; throw `HttpException` with a message that is safe
  to show.
- Do not rely on `EnsureCreated` outside development. Use migrations.
- Do not cache or publish an event payload containing data that belongs to one caller without keeping the caller in the
  key or the event (rule enforced from APP-06).

## 5. Checklist for the second review (APP-09)

- [ ] Every route is protected or explicitly anonymous; a test per resource route covers anonymous, authenticated without
      the policy, and with the policy.
- [ ] 401 and 403 are problem details and reveal nothing about why.
- [ ] Token validation rejects expired, wrong audience, wrong issuer and wrong signature; start-up fails on a missing or
      weak key; no key in logs or responses.
- [ ] Security defaults are on by default and each has a test: HTTPS redirection and HSTS outside development, headers, rate
      limit (429), body size (413), CORS only when configured.
- [x] Nested validation has depth and size limits and does not loop on cycles.
- [ ] Cache keys include the caller or a vary key for caller-specific data; cached data is not trusted.
- [ ] Event listeners run with the caller's scope; a failing listener does not hide the others or leak details.
- [ ] No secret in the repository, in CI logs, in problem details or in generated files.
- [ ] NuGet audit is clean; new dependencies are justified.
- [ ] Every new public API is documented and marked as a prototype or approved as stable.
