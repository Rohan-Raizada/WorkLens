# PLT: Platform capabilities (PLT-01 .. PLT-18)

Cross-cutting capabilities with no screens. Each section: purpose, design decision (library or pattern, and where it lives), configuration keys, failure modes, and a scenario table that is the test contract (`PLT-S<nn>`).

Project layout assumed (from the architecture doc): `WorkLens.Api` (controllers, middleware, DI), `WorkLens.Application` (services, DTOs, validators, strategy interfaces), `WorkLens.Domain` (entities, enums, rules, constants), `WorkLens.Infrastructure` (EF Core, repositories, formatters, jobs), `WorkLens.Tests.*`. Frontend: React + TypeScript SPA.

Cross-cutting rules that several capabilities rely on:
- **No magic strings.** Permission codes, error codes, setting keys, cache keys, policy names, claim types, header names and config keys are constants or enums in `WorkLens.Domain/Constants`. Generated TypeScript mirrors (`permissions.generated.ts`, `errorCodes.generated.ts`, `validationLimits.generated.ts`) are produced by a build step and CI fails on drift.
- **Time is injected** (`TimeProvider`); `DateTime.Now/UtcNow`, `Guid.NewGuid` for keys (use `Guid.CreateVersion7`) and `Thread.Sleep` are banned through `BannedSymbols.txt`.
- **Banned APIs list** (compile-time, `Microsoft.CodeAnalysis.BannedApiAnalyzers`): `IsInRole`, `[Authorize(Roles=...)]`, `ExecuteUpdate/ExecuteDelete` outside allow-listed classes, `DateTime.Now/UtcNow`, `Console.WriteLine`, `string.Format` with SQL, `.Result/.Wait()` on tasks.

---

## PLT-01 Permission-based RBAC engine

**Purpose.** Roles are bundles of permissions held in the database; every check in the system is on a permission code, never a role name. Data scope (self/team/project/all) is applied on top, in the query.

**Design decision.**
- Tables `Role`, `Permission`, `RolePermission`, `UserRole`. Effective permissions of a user = **union** over the user's roles.
- Codes live in `Permissions` constants (`Permissions.Reports.ViewTeam = "reports.view.team"`, ...) mirrored 1:1 with the catalog; the permission seeder inserts missing rows and a startup validator fails the app if the DB has a code unknown to the constants (or the reverse).
- The access token carries `sub`, `name`, `role` ids (not permissions) and `pv` (the user's permission-set version). `IPermissionProvider.GetAsync(userId)` resolves permissions from role ids with a cached lookup (`IMemoryCache`, key `perm:{roleId}:{roleVersion}`, absolute expiry 60 s, plus eviction when roles change; multi-instance staleness bounded by the 60 s TTL).
- `[HasPermission(Permissions.X, ...)]` attribute -> `PermissionPolicyProvider : IAuthorizationPolicyProvider` builds a policy per code on demand -> `PermissionAuthorizationHandler` checks the resolved set. `any-of` is supported (`[HasPermission(A, B)]`).
- **Deny by default:** `FallbackPolicy` requires an authenticated user **and** endpoint metadata `HasPermission`, `[Authenticated]` (named policy for reference data) or `[AllowAnonymous]`; an endpoint with none returns 403. A test enumerates every route and asserts it carries one of the three.
- Data scope: `IDataScopeResolver.Resolve(permissionGroup)` returns the widest of `Self < Team < Project < All` among held permissions; `ScopeSpecification` (PLT-05) turns it into a SQL predicate. Out-of-scope identifiers return 403 `SCOPE_FORBIDDEN` or 404 as each feature states.
- Active-user check: handler also verifies the user is active through a cached `UserStatus` (60 s), so a deactivated user is cut off within a minute, not at token expiry.
- Frontend: `GET /api/v1/auth/me` returns permission codes; `usePermissions()` and `<PermissionGate permission=... any=[...]>` hide UI; this is **UX only**, the API enforces. Route config declares a required permission per route; no component compares role names (ESLint `no-restricted-syntax` on the string literals `"ADM"`, `"MGR"`, ...).

**Configuration keys.** `Auth:Permissions:CacheSeconds` (60), `Auth:UserStatus:CacheSeconds` (60), `Auth:Jwt:AccessTokenMinutes` (15).

**Failure modes.** Cache stale after role edit: at most 60 s. User with no roles: empty set, every permissioned call 403. DB permission code unknown to code: startup fails (fail fast). Permission service down: authorisation fails closed (403/503), never open. Endpoint added without metadata: 403 and the route-enumeration test fails the build.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S01 | Given a user with roles A and B, then effective permissions are the union and no role name is consulted | Unit |
| PLT-S02 | Given an endpoint with no authorisation metadata, then a request returns 403 (deny by default) | Integration |
| PLT-S03 | Given every registered route, then each has HasPermission, Authenticated or AllowAnonymous (route enumeration test) | Integration |
| PLT-S04 | Given a permission removed from a role, then within the cache TTL the next request is denied; after explicit eviction, immediately | Integration |
| PLT-S05 | Given a user deactivated, then their still-valid access token is rejected within 60 s | Integration |
| PLT-S06 | Given a DB permission code missing from the constants, then startup fails with a clear message | Integration |
| PLT-S07 | Given a user with `reports.view.team` and `reports.view.all`, then scope resolves to All | Unit |
| PLT-S08 | Given a call to `IsInRole` or `[Authorize(Roles=...)]` in source, then the analyzer fails the build | Unit |
| PLT-S09 | Given `/auth/me`, then it lists permission codes and the UI hides an action lacking its code while the API still returns 403 if called directly | E2E |
| PLT-S10 | Given the generated TypeScript permissions file is stale versus the C# constants, then CI fails | Unit |

---

## PLT-02 Global exception handling, ProblemDetails, stable error codes

**Purpose.** One predictable error contract for every failure, safe for clients (stable machine codes) and for security (no internals leaked).

**Design decision.**
- `IExceptionHandler` (global) + `AddProblemDetails()`; responses are `application/problem+json` per RFC 9457.
- Shape:
  ```json
  { "type": "https://worklens.app/errors/concurrency-conflict", "title": "Concurrency conflict",
    "status": 409, "detail": "The resource was modified by someone else.", "instance": "/api/v1/categories/3f..",
    "errorCode": "CONCURRENCY_CONFLICT", "traceId": "00-7c1f...-01",
    "errors": { "name": [ { "code": "TOO_LONG", "message": "Max 60 characters" } ] },
    "currentVersion": "AAAAAAAB1Zk=" }
  ```
  `errors` appears for validation failures (field path in camelCase, nested `items[2].minutes`); `currentVersion` and `current` appear on 409.
- Exceptions: `DomainException(ErrorCode, params)` -> HTTP status from a single `ErrorCatalog` map (code -> status, title, type slug). `ValidationException` -> 422. `DbUpdateConcurrencyException` -> 409. Not found -> 404. `UnauthorizedAccessException`/auth failures -> 401/403. Malformed JSON -> 400 `MALFORMED_REQUEST`. Unsupported media -> 415. Route missing -> 404 `ROUTE_NOT_FOUND`. Unhandled -> 500 `INTERNAL_ERROR` with generic detail; the stack trace is never returned outside `Development`.
- `ErrorCodes` is one static class (UPPER_SNAKE constants); each has an `errors.<CODE>` message key on the frontend (PLT-15). A test asserts every code is in the catalog and has an en message.
- `traceId` equals the `Activity` trace id and the audit `CorrelationId` (PLT-04, ADT-02). 5xx are logged at Error with the exception; 4xx at Information/Warning without stack.
- Frontend: a single `ApiError` class parsed from ProblemDetails; global handler maps `errorCode` to toast/inline errors; 401 triggers one silent refresh then retry (AUTH-02).

**Configuration keys.** `Errors:IncludeExceptionDetails` (false; true only in Development), `Errors:TypeBaseUri`.

**Failure modes.** Exception inside the handler: fall back to a minimal static 500 body. Response already started: log and abort the connection. Exception messages from SQL/EF never reach `detail`.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S11 | Given a DomainException with code X, then the response has the mapped status, `errorCode` X, `traceId`, content type problem+json | Integration |
| PLT-S12 | Given an unhandled exception in Production, then 500 INTERNAL_ERROR with a generic detail and no stack trace or SQL text | Integration |
| PLT-S13 | Given invalid input, then 422 with `errors` keyed by camelCase field path including nested array indexes | Integration |
| PLT-S14 | Given a stale rowversion, then 409 CONCURRENCY_CONFLICT with `currentVersion` | Integration |
| PLT-S15 | Given malformed JSON, then 400 MALFORMED_REQUEST; given wrong content type, 415 | Integration |
| PLT-S16 | Given an unknown route, then 404 ROUTE_NOT_FOUND in the same shape | Integration |
| PLT-S17 | Given the error catalog, then every error code constant maps to a status and has a frontend message key | Unit |
| PLT-S18 | Given `traceId` in an error, then it matches the `X-Correlation-Id` response header and the log entry | Integration |
| PLT-S19 | Given a 401 on the frontend, then one silent refresh is attempted and the request replayed; a second 401 routes to session-expired | Component |

---

## PLT-03 Request validation pipeline (FluentValidation)

**Purpose.** Structural validation is declarative, uniform and runs before any handler; business rules stay in the domain rule chain.

**Design decision.**
- One `AbstractValidator<TRequest>` per request DTO in `WorkLens.Application`, discovered by assembly scan. A minimal-API/MVC filter (`ValidationFilter`) runs the validator first and throws `ValidationException` -> 422 (PLT-02). Validators are **pure** (no DB): uniqueness and state rules live in services/rules (`IWorkLogRule` chain) and surface as `DomainException`.
- Limits are constants (`ValidationLimits.CodeMaxLength = 40`, `NameMaxLength = 60`, `DescriptionMaxLength = 250`, `MaxMinutesPerLog = 1440`) and codes are constants (`ValidationCodes.Required, TooLong, TooShort, OutOfRange, InvalidFormat, NotUnique`); the limits are generated to TypeScript so the zod schemas on the frontend use the same numbers.
- `CascadeMode.Stop` per property; collections validated with child validators; strings trimmed by a model-binding normaliser before validation; `JsonUnmappedMemberHandling.Disallow` rejects unknown JSON fields with `UNKNOWN_FIELD` (stops mass-assignment); request body limit 1 MB.
- Architecture test: every type used as a controller body or query-bound request has a validator (or is attributed `[NoValidation]` with a reason).

**Configuration keys.** `Validation:MaxRequestBodyBytes` (1,048,576), `Validation:RejectUnknownFields` (true).

**Failure modes.** Validator throws: 500 (bug) with trace. Two errors on one field: only the first is returned (Stop) to keep messages calm. Client/server limit drift: prevented by generation, CI diff.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S20 | Given an empty required field, then 422 with `errors.name[0].code = REQUIRED` and the handler is not invoked | Integration |
| PLT-S21 | Given a 61-character name where max is 60, then TOO_LONG; given 60 characters, accepted | Unit |
| PLT-S22 | Given a JSON body with an unknown property `isAdmin`, then 422 UNKNOWN_FIELD and nothing is bound | Integration |
| PLT-S23 | Given a body over 1 MB, then 413 | Integration |
| PLT-S24 | Given padded input `"  Dev  "`, then it is trimmed before validation and stored trimmed | Unit |
| PLT-S25 | Given a request DTO without a validator, then the architecture test fails | Unit |
| PLT-S26 | Given a collection item invalid, then the error key is `items[2].minutes` | Unit |
| PLT-S27 | Given generated TypeScript limits differ from C#, then CI fails | Unit |

---

## PLT-04 Structured logging with correlation ID

**Purpose.** Every log line and every error can be tied to one request, searchable, and free of secrets.

**Design decision.**
- **Serilog** with `Serilog.AspNetCore`, compact JSON to console (collected by the platform) and an async sink to the log store (Seq or OpenTelemetry collector) wrapped in `Serilog.Sinks.Async` (bounded queue 10,000, `blockWhenFull: false`).
- Correlation: W3C `traceparent` is the source of truth (`Activity.TraceId`). Middleware accepts `X-Correlation-Id` only if it matches `^[A-Za-z0-9-]{8,64}$`, otherwise generates one; the id is pushed to `LogContext`, echoed in the `X-Correlation-Id` response header, set as ProblemDetails `traceId`, stored in audit `CorrelationId`, and forwarded to outbound calls and background jobs spawned by the request.
- Enrichers: `CorrelationId`, `UserId` (GUID, not name or email), `RequestPath`, `Environment`, `AppVersion`, `Source` (Api/Job).
- Request logging via `UseSerilogRequestLogging` (method, route template not raw path, status, elapsed); health-check paths excluded; requests slower than `SlowRequestMs` logged at Warning.
- **Redaction:** destructuring policy masks any property named `password, token, secret, authorization, refreshToken, otp, connectionString`; request/response bodies are **not** logged; emails are logged only as hashes in security events.
- Levels: `Default Information`, `Microsoft.AspNetCore Warning`, `Microsoft.EntityFrameworkCore.Database.Command Warning` (Information in Development only), never `Debug` in Production without a time-boxed override.
- Frontend: generates a correlation id per user-initiated action, sends it as `X-Correlation-Id`, and shows `traceId` in the error UI.

**Configuration keys.** `Serilog:MinimumLevel:*`, `Logging:SlowRequestMs` (2000), `Logging:Sink:Seq:Url`, `Logging:RetentionDays` (30, set in the log store), `Logging:Redaction:PropertyNames`.

**Failure modes.** Sink down: requests unaffected, events dropped oldest-first with a self-log counter. Invalid inbound correlation id: replaced, not rejected. Log injection via the header: prevented by the regex.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S28 | Given no inbound id, then a correlation id is generated, returned in the header and present on every log line of the request | Integration |
| PLT-S29 | Given an inbound `X-Correlation-Id` with newline or 200 chars, then it is ignored and replaced | Unit |
| PLT-S30 | Given an object with `password` and `token` properties logged, then the sink output contains `***` | Unit |
| PLT-S31 | Given a login request, then no log line contains the password or the request body | Integration |
| PLT-S32 | Given a 500, then the Error log carries the exception and the same traceId as the response | Integration |
| PLT-S33 | Given the log sink is unreachable, then requests still succeed within normal latency | Integration |
| PLT-S34 | Given a health check call, then no request log is written | Integration |
| PLT-S35 | Given a background job run, then its log lines have Source=Job and a fresh correlation id | Integration |

---

## PLT-05 Generic paging, sorting, filtering (specification pattern)

**Purpose.** All list endpoints behave identically and cannot be abused to run unbounded or unindexed queries.

**Design decision.**
- `ISpecification<T>` (criteria, includes, ordering, paging) with `AndSpecification`, so scope (PLT-01), soft-delete and user filters compose. `IReadRepository<T>.ListAsync(spec)` and `CountAsync(spec)`; one `PagedResult<T> { Items, Page, PageSize, TotalCount, TotalPages }`.
- `PagedQuery`: `page` (1-based, default 1), `pageSize` (default 25, max 100: `PAGE_SIZE_TOO_LARGE`), `sort=field:asc,field2:desc`, `includeTotal` (default true). Sort and filter fields are **whitelisted per resource** in a `ResourceQueryMap<T>` (field name -> expression, allowed operators `eq, in, gte, lte, contains, startsWith`); anything else: `SORT_FIELD_INVALID`, `FILTER_FIELD_INVALID`, `FILTER_OPERATOR_INVALID`. Operators and field names are constants.
- Deterministic order: `Id` is always appended as the last sort key, so paging is stable. `contains` escapes `% _ [` for LIKE; `in` lists max 100 values.
- Page beyond the last: 200 with empty `items`. `includeTotal=false` skips the `COUNT`.
- **Keyset variant** `KeysetPagedQuery` (cursor = base64 of last sort key + id, HMAC-signed to prevent tampering) for very large tables (audit, notifications).
- Frontend: `useDataTable` hook maps [DataTable] state (page, sort, filters) to the query string and back (shareable URLs); debounced search 300 ms.

**Configuration keys.** `Paging:DefaultPageSize` (25), `Paging:MaxPageSize` (100), `Paging:MaxInListSize` (100).

**Failure modes.** Unindexed sort field: not whitelisted, so impossible. Count timeouts: `includeTotal=false` fallback in the UI for huge sets. Concurrent inserts: stable keyset pages.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S36 | Given 60 rows and pageSize 25, then page 3 returns 10 items, totalPages 3, totalCount 60 | Unit |
| PLT-S37 | Given pageSize 101, then 422 PAGE_SIZE_TOO_LARGE | Unit |
| PLT-S38 | Given sort on a non-whitelisted field, then 422 SORT_FIELD_INVALID | Unit |
| PLT-S39 | Given two rows with equal sort values, then order is stable across pages (Id tie-break) | Integration |
| PLT-S40 | Given a `contains` filter with `%`, then it is matched literally | Integration |
| PLT-S41 | Given scope plus filter specifications, then the generated SQL has both predicates and soft-deleted rows excluded | Integration |
| PLT-S42 | Given page 99 of 3, then 200 with empty items | Unit |
| PLT-S43 | Given a tampered keyset cursor, then 422 INVALID_CURSOR | Unit |
| PLT-S44 | Given the table state changes, then the URL query updates and reload restores the same view | Component |

---

## PLT-06 Soft delete and optimistic concurrency

**Purpose.** Deleted business data stays recoverable and auditable; concurrent edits never silently overwrite each other.

**Design decision.**
- `ISoftDeletable { IsDeleted, DeletedUtc, DeletedBy }`. A global EF query filter `e => !e.IsDeleted` is applied by convention to every implementing entity. `IgnoreQueryFilters()` is allowed only in allow-listed code (restore, audit, reports that explicitly need deleted rows) and enforced by banned-symbol exceptions in named classes.
- Unique indexes are **filtered** `WHERE IsDeleted = 0` so a code can be reused after deletion where the feature allows it (and CFG states where it does not: reference data is never deleted).
- Soft delete is a domain method (`entity.MarkDeleted(actor, now)`) that also handles dependants (for example deleting a log recalculates totals); audit records it as `Delete` (ADT-02). Hard delete only through the retention/purge jobs.
- Concurrency: every mutable aggregate has `[Timestamp] byte[] RowVersion`. DTOs expose `version` (base64) and responses set `ETag`; updates require `If-Match` (absent: 428 `PRECONDITION_REQUIRED`); EF concurrency exception -> 409 `CONCURRENCY_CONFLICT` with `currentVersion` and the current resource so the UI can show a merge/reload dialog. Editing a row deleted meanwhile: 409 `RESOURCE_DELETED`.
- State-machine actions (approve, submit) use the same version check, so two managers cannot both approve.

**Configuration keys.** none (conventions); `Retention:SoftDeletedPurgeDays` is owned by PLT-18.

**Failure modes.** A forgotten filter on raw SQL/Dapper report queries: report queries use a shared `WHERE IsDeleted = 0` fragment helper, and PLT-S49 asserts it. Lost update on retry: the retry uses the new version explicitly chosen by the user.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S45 | Given a soft-deleted work log, then ordinary queries do not return it and the row still exists | Integration |
| PLT-S46 | Given a soft-deleted category code is checked for uniqueness, then the filtered index behaves as the feature specifies | Integration |
| PLT-S47 | Given two clients editing version V, then the first succeeds and the second gets 409 with `currentVersion` and `current` | Integration |
| PLT-S48 | Given an update without If-Match, then 428 PRECONDITION_REQUIRED | Integration |
| PLT-S49 | Given a Dapper report query, then deleted rows are excluded (shared fragment test) | Integration |
| PLT-S50 | Given an entity deleted after a client loaded it, when the client saves, then 409 RESOURCE_DELETED | Integration |
| PLT-S51 | Given two managers approving the same timesheet, then exactly one succeeds | Integration |
| PLT-S52 | Given `IgnoreQueryFilters` used outside the allow-list, then the analyzer fails the build | Unit |
| PLT-S53 | Given a 409 in the UI, then the conflict dialog offers Reload and Review my changes | Component |

---

## PLT-07 Dates: UTC instants, DateOnly work dates, per-office time zones

**Purpose.** Eliminate time-zone and DST bugs: the "day" a log belongs to is a business date, instants are UTC, and each office has its own IANA zone.

**Design decision.**
- Two kinds of time values, never mixed:
  1. **Work dates** (`WorkDate`, leave dates, holiday dates, week starts): .NET `DateOnly` -> SQL `date`, JSON `yyyy-MM-dd`.
  2. **Instants** (`CreatedUtc`, `RaisedUtc`, `SentUtc`, audit `OccurredUtc`): `DateTime` kind Utc -> `datetime2(3)`, JSON ISO 8601 with `Z`. Column names end `Utc`.
- `TimeProvider` is injected everywhere (`FakeTimeProvider` in tests); `DateTime.Now/UtcNow` banned.
- `IOfficeClock` converts instant -> local date/time with `TimeZoneInfo` for the office's IANA id (ICU globalization enabled in the container; `TimeZoneConverter` fallback on Windows). `Today(officeId)` is the business "today"; "future-dated log" means after the employee office's today.
- The client sends `workDate` explicitly for logs; the server only validates it (not in the office's future, within edit window). Instants-to-date conversions (blocker raised, task completed, attendance) use the **employee's office zone**.
- Start/end time logs store local `TimeOnly` start/end plus `WorkDate`; duration is computed with the zone's real offsets. A local time that does not exist (spring-forward gap) is rejected `INVALID_LOCAL_TIME`; an ambiguous one (fall-back) takes the first occurrence. Expected hours are a configured number of hours, not elapsed time, so a 23/25-hour day changes nothing.
- Frontend: `date-fns` and `@date-fns/tz`; a `parseDateOnly("2026-12-10")` helper builds a local date without UTC shifting (never `new Date("2026-12-10")`); ESLint `no-restricted-syntax` flags `new Date(string)` and `toISOString().slice(...)` for dates. Display instants in the viewer's office zone with UTC in a tooltip.

**Configuration keys.** `Time:SystemTimeZone` (UTC, for jobs), `Time:EnableIcu` (true). Per-office zones are data (CFG-04).

**Failure modes.** Unknown IANA id: rejected at CFG-04. TZ database outdated: the container image is rebuilt monthly (tzdata). Office zone change after logs exist: blocked (CFG-04).

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S54 | Given `DateOnly 2026-12-10` serialised and deserialised, then it stays `2026-12-10` regardless of server zone | Unit |
| PLT-S55 | Given an instant 2026-12-10T22:30:00Z for Asia/Kolkata, then the local date is 2026-12-11 | Unit |
| PLT-S56 | Given Europe/London on the spring-forward day, then 01:30 local is `INVALID_LOCAL_TIME` | Unit |
| PLT-S57 | Given an ambiguous local time on fall-back, then the first occurrence is used and duration math is deterministic | Unit |
| PLT-S58 | Given a log dated tomorrow in the employee's zone but today in UTC, then it is rejected as future-dated | Unit |
| PLT-S59 | Given a log dated today in Auckland while it is still yesterday in UTC, then it is accepted | Unit |
| PLT-S60 | Given `DateTime.UtcNow` used in source, then the build fails (banned symbol) | Unit |
| PLT-S61 | Given the frontend date helper, then `parseDateOnly("2026-12-10")` is Dec 10 in any browser zone (run under TZ=Pacific/Kiritimati and TZ=America/Los_Angeles) | Component |
| PLT-S62 | Given the DST change week, then expected hours for 5 working days equal 5 x hoursPerDay | Unit |

---

## PLT-08 Background jobs (escalation, reminders, outbox dispatch)

**Purpose.** Run scheduled and recurring work reliably across multiple instances, exactly once per schedule slot, with visibility.

**Design decision.**
- **Quartz.NET** with the persistent ADO.NET job store on SQL Server in **clustered mode** for scheduled jobs (one node fires each trigger). The high-frequency `OutboxDispatcher` is a plain `BackgroundService` (NTF-02) using row locking instead.
- Jobs: `BlockerEscalationJob` (hourly; evaluates working-day ageing per owner office), `MissingLogReminderJob` (hourly; for each office where local time is 17:30 and not run today), `EventReminderJob` (hourly), `NotificationPurgeJob`, `OutboxPurgeJob`, `ExportCleanupJob` (daily), `TimesheetAutoOpenJob` (weekly, per week start).
- Each job inherits `JobBase`: `[DisallowConcurrentExecution]`, runs under `SystemActor("job:<Name>")` (ADT-02), opens a DI scope, sets a fresh correlation id, applies a timeout (`Jobs:DefaultTimeoutMinutes`), and records a `JobRunLog(JobName, ScopeKey, RunDate)` with a unique index so a retriggered run for the same slot is a no-op (idempotence). Business writes use dedup keys (NTF-01/02).
- Misfire policy `FireOnceNow` (after downtime, run once, not N catch-up runs). Jobs skip holidays/week-offs where the feature says so (reminders).
- Three consecutive failures mark the job unhealthy: the health check (PLT-11) goes Degraded and DSH-03 alerts show it.

**Configuration keys.** `Jobs:<Name>:Enabled`, `Jobs:<Name>:Cron`, `Jobs:DefaultTimeoutMinutes` (5), `Jobs:Quartz:Clustered` (true), `Jobs:Quartz:InstanceId` (AUTO).

**Failure modes.** Node dies mid-job: Quartz recovers the trigger, the idempotence guard prevents duplicate effects. Job throws: logged, retried at the next scheduled slot (no tight retry loop). Clock skew between nodes: Quartz cluster check-in tolerance 15 s.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S63 | Given two app instances, then a trigger fires on exactly one | Integration |
| PLT-S64 | Given the escalation job runs twice for the same hour, then blockers are escalated once and one notification exists (JobRunLog and DedupKey) | Integration |
| PLT-S65 | Given the app was down over 3 slots, then on restart the job runs once (FireOnceNow) | Integration |
| PLT-S66 | Given a job throws, then the error is logged with the job name and the next slot still runs | Integration |
| PLT-S67 | Given three consecutive failures, then the job health reports Degraded | Unit |
| PLT-S68 | Given local time 17:30 in Pune but 12:00 in London, then reminders go only to Pune employees, skipping holiday and leave days | Unit |
| PLT-S69 | Given a job running over its timeout, then it is cancelled and recorded as timed out | Unit |
| PLT-S70 | Given a job writes entities, then audit rows show `job:<Name>` as actor | Integration |

---

## PLT-09 Caching of configuration and permission sets

**Purpose.** Keep hot, rarely changing data (settings, reference data, permission sets) off the database without serving wrong data. Priority P2.

**Design decision.**
- `ICacheService` wrapper over `IMemoryCache` (swap to `IDistributedCache`/Redis behind the same interface later). Typed keys only from `CacheKeys` (`settings`, `categories`, `activityTypes`, `offices`, `perm:{roleId}:{ver}`, `userStatus:{id}`, `holidays:{officeId}:{year}`, `dash:{userId}:{variant}:{permVer}`).
- `GetOrCreateAsync` with **single-flight** per key (`SemaphoreSlim` keyed) to stop stampedes; size-limited cache (`SizeLimit` 100 MB, entry sizes set).
- TTLs: settings 5 min, reference data 10 min, holidays 1 h, permission sets 60 s, user status 60 s, dashboards 60 s / 5 min.
- Invalidation: services call `ICacheService.Evict(key)` after commit (via a post-commit hook, never before commit). For multi-instance consistency a `CacheVersion` row per key group is bumped on write and polled every 15 s; a changed version evicts locally. Worst-case staleness = poll interval (documented per cache).
- **Never** cache per-user data without the user id in the key, and never cache authorisation decisions beyond 60 s. Report results are not cached (reports.md 0.6).

**Configuration keys.** `Cache:SizeLimitMb` (100), `Cache:Ttl:<Group>Seconds`, `Cache:VersionPollSeconds` (15), `Cache:Provider` (`Memory | Redis`).

**Failure modes.** Cache miss storm: single-flight. Eviction before commit then rollback: avoided by post-commit hook. Stale on other instance: bounded by poll interval. Memory pressure: size limit evicts LRU.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S71 | Given 50 concurrent requests on a cold key, then the loader runs once | Unit |
| PLT-S72 | Given a settings save, then after commit the key is evicted and the next read returns the new value | Integration |
| PLT-S73 | Given a rolled-back save, then the cache is not evicted or poisoned | Integration |
| PLT-S74 | Given instance A writes and instance B holds the old value, then B refreshes within the poll interval | Integration |
| PLT-S75 | Given user-specific data, then the key contains the user id, and user B never receives user A's cached value | Unit |
| PLT-S76 | Given the TTL elapses, then the value is reloaded | Unit |

---

## PLT-10 Rate limiting

**Purpose.** Throttle brute force, enumeration, scraping and expensive operations without hurting normal use.

**Design decision.**
- ASP.NET Core built-in `RateLimiter` middleware with named policies, partitioned by authenticated user id, else client IP (`ForwardedHeaders` configured with known proxies so the IP is real). `QueueLimit = 0` (reject immediately).
- Policies and numbers:

| Policy | Applies to | Limit |
|---|---|---|
| `login` | `POST /auth/login` | 10 / min per IP **and** 5 / min per normalised identifier (sliding window, 6 segments) |
| `password-reset` | `POST /auth/forgot-password`, `/reset-password` | 3 / 15 min per email, 10 / hour per IP; always the same 202 response (no enumeration) |
| `refresh` | `POST /auth/refresh` | 30 / min per user |
| `export` | `POST /reports/*/export` | 10 / 10 min per user, max 3 concurrent jobs |
| `api` (global default) | everything else | 300 / min per user (sliding), 100 / min per anonymous IP |

- Rejections: 429 ProblemDetails `RATE_LIMITED` with `Retry-After` (seconds) and `RateLimit-Limit/Remaining/Reset` headers. Every rejection is logged at Warning with policy and partition (hashed).
- Distinct from **account lockout** (AUTH-05: 5 failures locks 15 min), which is stored per account; limits protect the endpoint, lockout protects the account.
- Counters are per instance (limit is effectively N x with N instances), accepted for MVP; a Redis-backed limiter replaces it behind the same policy names (P3).
- Frontend: honours `Retry-After`, disables the submit button with a countdown, no automatic hammering retries.

**Configuration keys.** `RateLimiting:<Policy>:PermitLimit`, `:WindowSeconds`, `:Segments`, `RateLimiting:Enabled` (false only in integration tests that do not target limits), `ForwardedHeaders:KnownProxies`.

**Failure modes.** Shared office IP: user-id partitioning for authenticated traffic and generous per-IP limits except for login. Proxy misconfiguration (all users one IP): startup check warns if `KnownProxies` is empty in Production.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S77 | Given 6 login attempts in a minute for one email, then the 6th returns 429 with Retry-After | Integration |
| PLT-S78 | Given 11 login attempts from one IP with different emails, then the 11th is 429 | Integration |
| PLT-S79 | Given forgot-password for an unknown and a known email, then both return identical 202 bodies and timing class; the 4th request in 15 min per email is 429 | Integration |
| PLT-S80 | Given the 11th export in 10 minutes, then 429 RATE_LIMITED | Integration |
| PLT-S81 | Given user A is limited, then user B on the same IP is unaffected on authenticated policies | Integration |
| PLT-S82 | Given a 429 in the UI, then the button shows a countdown from Retry-After and no automatic retry fires | Component |
| PLT-S83 | Given Production with no known proxies configured, then startup logs a warning | Unit |

---

## PLT-11 Health checks (liveness and readiness)

**Purpose.** Let orchestrators restart dead instances and stop routing to unready ones, and let operators see degradation early.

**Design decision.**
- Three endpoints via `AddHealthChecks()` with tags: `GET /health/live` (tag `live`: process responding, **no dependency calls**), `GET /health/ready` (tag `ready`: SQL Server `SELECT 1` with 3 s timeout, pending-migration check, Quartz scheduler running, outbox backlog check), `GET /health/startup` (200 once migrations and seed have completed).
- Statuses: `Healthy` 200, `Degraded` 200 (not removed from rotation, alerts fire: outbox backlog older than 15 min, job unhealthy, dead-lettered email), `Unhealthy` 503.
- Public responses are minimal (`{"status":"Healthy"}`). Component detail is exposed only when `Health:ExposeDetails=true` (non-production) or on an internal-only port; never reveals connection strings or exception text.
- Orchestrator settings: liveness period 10 s, timeout 2 s, 3 failures; readiness period 10 s, timeout 3 s, 3 failures; startup up to 60 attempts x 5 s. Results cached 5 s to avoid probe-induced load.
- Frontend: a static `/healthz` of the SPA host is independent.

**Configuration keys.** `Health:ExposeDetails` (false), `Health:CacheSeconds` (5), `Health:Sql:TimeoutSeconds` (3), `Health:Outbox:DegradedAfterMinutes` (15).

**Failure modes.** DB down: readiness 503 (traffic stops), liveness stays 200 (no restart storm). Slow DB: timeout -> Unhealthy. Probe flood: cached.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S84 | Given the database is unreachable, then /health/live is 200 and /health/ready is 503 | Integration |
| PLT-S85 | Given pending migrations, then readiness and startup are not Healthy | Integration |
| PLT-S86 | Given an outbox message pending for 16 minutes, then readiness body status is Degraded and HTTP 200 | Integration |
| PLT-S87 | Given Production defaults, then the response contains no component names, versions or exception text | Integration |
| PLT-S88 | Given repeated probes within 5 seconds, then the SQL check runs once | Unit |
| PLT-S89 | Given /health/live, then it makes no database call | Unit |

---

## PLT-12 API versioning and OpenAPI

**Purpose.** Evolve the API without breaking clients and keep the contract machine-readable and tested.

**Design decision.**
- `Asp.Versioning.Mvc`: URL segment versioning `/api/v1/...`; `api-supported-versions` and `api-deprecated-versions` response headers; an unsupported version returns 400 `API_VERSION_UNSUPPORTED`. A new major version is only for breaking changes; additive changes stay in v1. A deprecated version is supported for at least 6 months and announces `Deprecation` and `Sunset` headers.
- OpenAPI generated by `Microsoft.AspNetCore.OpenApi` (.NET 10) per version, with Bearer security scheme, XML doc summaries, stable `operationId`s (`Resource_Action`), ProblemDetails response schemas, and a `[ProducesErrorCode(ErrorCodes.X)]` attribute that documents the error codes of each operation (matches the tables in these specs). UI (Scalar or Swagger UI) is enabled in Development and Staging only; production serves the JSON only if `OpenApi:ExposeInProduction` is true.
- The generated `openapi.v1.json` is **committed**; CI regenerates it and fails when it differs (forces conscious API changes) and runs `oasdiff breaking` against `main` (breaking change in the same version fails the build).
- The frontend API client and types are **generated** from the spec (`openapi-typescript` + typed fetch wrapper) in CI; a drift check fails if the committed generated client is stale.

**Configuration keys.** `Api:DefaultVersion` (1.0), `Api:ReportApiVersions` (true), `OpenApi:ExposeInProduction` (false), `OpenApi:UiEnabled` (Development, Staging).

**Failure modes.** Missing documentation attribute: analyzer/test warns; a controller without a version attribute fails the route-enumeration test. Breaking change slipped: caught by oasdiff.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S90 | Given `/api/v1/...`, then responses include `api-supported-versions: 1.0` | Integration |
| PLT-S91 | Given `/api/v9/...`, then 400 API_VERSION_UNSUPPORTED | Integration |
| PLT-S92 | Given the regenerated OpenAPI differs from the committed file, then CI fails | Unit |
| PLT-S93 | Given a removed response field versus main in the same version, then the oasdiff gate fails | Unit |
| PLT-S94 | Given every operation, then it has an operationId, a security requirement (or explicit anonymous) and a ProblemDetails default response | Unit |
| PLT-S95 | Given Production defaults, then the Swagger UI route returns 404 | Integration |
| PLT-S96 | Given the generated TS client is stale, then CI fails | Unit |

---

## PLT-13 CI/CD pipeline with quality gates

**Purpose.** Nothing reaches `main` or production without automated proof of quality, security and spec conformance.

**Design decision.** YAML pipeline in the repo (Azure Pipelines or GitHub Actions; the stages are the same), triggered on every PR and on `main`.
- **PR gates (all required, branch policy needs 1+ reviewer plus all checks):**
  1. Backend: restore, build with `TreatWarningsAsErrors`, `dotnet format --verify-no-changes`, analyzers (Roslyn, banned APIs), unit tests with coverage (**line >= 85%, branch >= 75% overall; Domain and Application >= 90% line; changed lines >= 90%** via diff-cover), integration tests against SQL Server in a Testcontainers container.
  2. Frontend: `tsc --noEmit`, ESLint with `--max-warnings 0` (includes `jsx-a11y`, `i18next/no-literal-string`, `react-hooks`, no-restricted-syntax rules), unit/component tests (Vitest or Jest, RTL, jest-axe) with thresholds statements 85 / branches 80, build.
  3. **Spec traceability:** a script parses scenario IDs from `docs/features/*.md`; every ID must appear in at least one test (`[Trait("Scenario","RPT-S12")]` or `it("RPT-S12 ...")`) and every test-referenced ID must exist in the docs. Failure lists missing or unknown IDs.
  4. Contract: OpenAPI regeneration and breaking-change check (PLT-12), generated TS client and permission/error-code/limit mirrors in sync, `dotnet ef migrations has-pending-model-changes`.
  5. Security: `dotnet list package --vulnerable --include-transitive` and `npm audit --omit=dev --audit-level=high` (fail on High+), secret scan (gitleaks), SAST (CodeQL), container image scan (Trivy), SBOM (CycloneDX) published as an artefact.
  6. E2E smoke (Playwright, Chromium, 10 critical journeys incl. axe checks) on PR; full E2E and perf suite nightly.
- **Deploy:** build once, promote the same artefact: `dev` (auto on main), `staging` (auto after nightly green), `production` (manual approval, change ticket). Database migrations are an explicit pipeline step running the **idempotent SQL script** (`dotnet ef migrations script --idempotent`) with a restricted migration credential; the app does not migrate itself in prod. Post-deploy smoke test against `/health/ready` and a synthetic login. Rollback = redeploy the previous artefact; migrations follow expand/contract so the previous app version still works.
- Flaky tests are quarantined by tag with an owner and a 14-day expiry, never skipped silently.

**Configuration keys (pipeline variables).** `Coverage:Line` (85), `Coverage:Branch` (75), `Coverage:NewCode` (90), `Audit:FailLevel` (high), `E2E:Browsers` (chromium).

**Failure modes.** Gate flapping: Testcontainers pinned versions, retry only infrastructure steps. Coverage gamed: mutation testing (Stryker.NET) nightly on Domain/Application with a 70% score floor reported, not blocking in P1.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S97 | Given a scenario ID in docs with no test carrying it, then the traceability step fails and lists it | Unit |
| PLT-S98 | Given a test referencing an ID absent from docs, then the step fails | Unit |
| PLT-S99 | Given line coverage 84.9%, then the pipeline fails; at 85.0% it passes | Unit |
| PLT-S100 | Given an ESLint warning, then the lint step fails (max-warnings 0) | Unit |
| PLT-S101 | Given a High severity vulnerable package, then the security stage fails | Unit |
| PLT-S102 | Given a pending EF model change without a migration, then the contract stage fails | Unit |
| PLT-S103 | Given a production deploy, then the migration script step runs before the app rollout and a failing script halts the deploy | Integration |
| PLT-S104 | Given a PR without the required reviewer or with a red check, then merge is blocked (branch policy export test) | Unit |

---

## PLT-14 Migrations and idempotent seed data

**Purpose.** Reproducible schema and reference data in every environment, safe to run repeatedly, never overwriting what admins edited.

**Design decision.**
- EF Core code-first migrations in `WorkLens.Infrastructure/Migrations`, one logical change per migration, reviewed like code. **Expand/contract** only: add nullable/default columns and backfill first; remove old columns in a later release. No data-destructive migration without an explicit review label.
- Deployment: idempotent script in the pipeline (PLT-13). Local/dev may set `Database:MigrateOnStartup=true`; the Production default is false and startup refuses to run with pending migrations (readiness fails).
- Seeding: `ISeeder` classes with explicit `Order`: `PermissionSeeder`, `SystemAdministratorRoleSeeder`, `DemoDataSeeder` (non-production only, and it creates its data through the same services the screens use), `AdminBootstrapSeeder`. **Business reference data is not seeded**: categories, activity types, offices, leave types, blocker types, holidays and roles are created by administrators in the UI (CFG-01 to CFG-07, EMP-08), optionally from suggested sets in code. Settings need no seeder: their definitions and defaults are in code and the database stores only admin overrides. Each **upserts by natural key** (`Code`, permission code) and never overwrites admin-editable fields (CFG rules). A global `sp_getapplock` serialises seeding across instances. Seeding runs in a transaction and is logged as `Source=Seed` audit rows.
- **Business roles are not seeded.** They are created and edited by administrators in the role editor (EMP-08). The only role the seeder owns is the protected **System Administrator** (`isSystem = true`): on every start-up it is granted every permission in the code catalog (new permissions added by a release are added to it automatically and logged). The permission catalog itself is re-synchronised from code: `Seed:PermissionSyncMode = Additive` (adds missing permissions only; default in prod) or `Strict` (also removes permissions not in code; default in dev/test); a removal also strips that code from every role and bumps the permission versions of the affected holders, and is audited. Roles created in the editor are never touched by the seeder.
- Admin bootstrap: from `Seed:AdminEmail` (secret/config), created only if no active user holds `roles.manage`; it is assigned the System Administrator role; the account gets a random temporary password printed **once** to the console/log of that first start (local setup, no email needed) with `mustChangePassword`; **no fixed default password exists anywhere**.
- Naming: tables PascalCase singular via configuration classes, `PK_`, `FK_`, `IX_` conventions; every table has `RowVersion` unless immutable (audit).

**Configuration keys.** `Database:MigrateOnStartup` (false), `Seed:Enabled` (true), `Seed:PermissionSyncMode`, `Seed:AdminEmail`, `Seed:DemoData` (false in Production).

**Failure modes.** Two instances starting together: applock. Seed fails midway: transaction rollback, startup fails visibly. Admin-created data is never touched by the seeder. Migration drift (model changed, no migration): CI gate.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S105 | Given an empty database, when all migrations are applied, then the schema matches the model (no pending changes) | Integration |
| PLT-S106 | Given the seed runs twice, then row counts are unchanged and no duplicates exist | Integration |
| PLT-S107 | Given a fresh database after seeding in production mode, then no categories, activity types, offices, leave types, blocker types or business roles exist, and only the permission catalog and System Administrator are present | Integration |
| PLT-S108 | Given Additive mode and a permission removed from code, then it stays on the role (and the diff is logged); in Strict mode it is removed | Integration |
| PLT-S109 | Given two instances seeding concurrently, then one waits on the applock and the data is correct | Integration |
| PLT-S110 | Given Production config with pending migrations, then readiness is not Healthy and the app does not auto-migrate | Integration |
| PLT-S111 | Given no active user has roles.manage, then the bootstrap admin is created with the System Administrator role and a one-time random temporary password that must be changed at first login | Integration |
| PLT-S112 | Given the idempotent script is applied twice, then the second run is a no-op | Integration |
| PLT-S113 | Given a custom role, then permission sync never changes it | Integration |

---

## PLT-15 i18n-ready text

**Purpose.** No user-facing string is hard-coded, so the product can add languages and adjust wording without code changes. Priority P2 (rules apply from day one, translations later).

**Design decision.**
- Frontend: `react-i18next` with ICU plural/select formatting; resource files `locales/<lng>/<module>.json`; key convention `module.screen.element` (for example `reports.weekly.digest.hours`). Backend error codes map to `errors.<CODE>`; validation codes to `validation.<CODE>` with parameters.
- ESLint `i18next/no-literal-string` is an **error** for JSX text and common attributes (`title`, `aria-label`, `placeholder`); an allow-list covers brand and symbols. CI also runs a key-usage check: keys used in code must exist; unused keys and missing translations per locale are reported (missing in non-default locale = warning, missing in default = error).
- Backend: APIs return codes plus parameters, not sentences; `title`/`detail` in ProblemDetails are English fallbacks. Emails are templates per culture (`<TemplateKey>.<culture>`), falling back to `en`. The digest text in RPT-01 is composed from message keys and parameters.
- Formatting through `Intl` (dates, numbers, hours) using the user's locale (profile EMP-06, else `Accept-Language`); the week-start and hours formatting come from settings, not the locale.
- Pseudo-locale `en-XA` (accents and +30% length) available in Development to find truncation; layouts use logical CSS properties (RTL-ready).

**Configuration keys.** `I18n:DefaultLocale` (en), `I18n:SupportedLocales` ([en]), `VITE_I18N_PSEUDO` (dev).

**Failure modes.** Missing key: falls back to English, logs a dev-only warning; in CI it fails for default-locale gaps. Placeholder mismatch between locales: caught by the key check.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S114 | Given JSX containing a literal English string, then ESLint errors | Unit |
| PLT-S115 | Given a key used in code but absent in `en`, then the key check fails | Unit |
| PLT-S116 | Given an API error code X, then the UI shows `errors.X` text, not the server `detail` | Component |
| PLT-S117 | Given a plural message with count 1 and 5, then ICU picks the right form | Unit |
| PLT-S118 | Given the pseudo-locale, then no critical text is truncated on the main screens (visual check) | E2E |
| PLT-S119 | Given a locale without a template, then the email falls back to `en` | Unit |

---

## PLT-16 Accessibility (WCAG 2.2 AA)

**Purpose.** The product is usable by keyboard and assistive technology and meets WCAG 2.2 Level AA.

**Design decision.**
- **Automated:** ESLint `jsx-a11y` (recommended + strict rules as errors); `jest-axe` in the component test of every page and shared component (zero violations); Playwright + `@axe-core/playwright` on every key route in CI (fails on serious/critical).
- **Design system rules** (shared components enforce them so features inherit them): colour contrast 4.5:1 for text and 3:1 for UI and chart marks (tokens validated in a unit test); visible focus ring that is never fully obscured by sticky headers (2.4.11, 2.4.12); minimum target size 24x24 CSS px (2.5.8); **no colour-only meaning** (status badges have text/icon); dragging has a non-drag alternative (Kanban "Move to" menu, 2.5.7); no re-entry of already supplied data (3.3.7); accessible authentication: paste allowed in password fields, no cognitive test (3.3.8); consistent help placement (3.2.6).
- Structure: skip-to-content link, one `h1` per page, landmarks, `lang` attribute, page `title` per route announced on navigation (focus moved to `h1`), forms with programmatic labels, errors linked via `aria-describedby`, an error summary that receives focus on submit failure, `aria-live="polite"` regions for toasts and counts (bell), dialogs/drawers trap and restore focus and close on Escape.
- Charts ([BarChart], [DonutChart]) always have a text summary and a data-table alternative, patterns or labels in addition to colour.
- Motion: `prefers-reduced-motion` respected; reflow supported at 400% zoom / 320 px width; sessions warn 2 minutes before expiry with an extend option (2.2.1).
- Manual per release: keyboard-only pass of the P1 journeys, NVDA + Firefox and VoiceOver + Safari smoke, recorded in the release checklist.

**Configuration keys.** `A11y:AxeFailOn` (serious), design-token contrast thresholds in the token test.

**Failure modes.** Third-party widget not accessible: replaced or wrapped; exceptions need a documented waiver with an expiry. Automated tools catch ~30-40% of issues, hence the manual pass.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S120 | Given any page component, then jest-axe reports zero violations | Component |
| PLT-S121 | Given the design tokens, then every text/background pair meets 4.5:1 and UI/chart pairs 3:1 | Unit |
| PLT-S122 | Given a form submit with errors, then focus moves to the error summary and each field has `aria-describedby` to its message | Component |
| PLT-S123 | Given the Kanban board, then every card can be moved with the keyboard through a menu without dragging | Component |
| PLT-S124 | Given a dialog, then focus is trapped, Escape closes it, and focus returns to the trigger | Component |
| PLT-S125 | Given the P1 journeys in Playwright, then axe finds no serious or critical violations | E2E |
| PLT-S126 | Given a password field, then paste is permitted | Component |
| PLT-S127 | Given a status badge, then it conveys meaning via text, not colour alone | Component |
| PLT-S128 | Given the session is 2 minutes from expiry, then an accessible warning with Extend appears | Component |
| PLT-S129 | Given 320 px width and 400% zoom, then no horizontal scrolling is needed for main content | E2E |

---

## PLT-17 Security hardening (CORS, headers, secrets, dependency scanning)

**Purpose.** Defence in depth for an internal but internet-reachable app holding HR-sensitive data.

**Design decision.**
- **CORS:** exact-origin allow-list from `Cors:AllowedOrigins` (no `*`, never with credentials); methods and headers explicit; preflight cached 10 min.
- **Response headers** (middleware, all responses): `Strict-Transport-Security: max-age=31536000; includeSubDomains` (HTTPS only), `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), microphone=(), geooffice=()`, `Cross-Origin-Opener-Policy: same-origin`, `Cross-Origin-Resource-Policy: same-origin`, `Cache-Control: no-store` on API responses, and for the SPA host a CSP: `default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self' <api-origin>; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'` (no `unsafe-inline`; Vite build uses hashed assets). `Server` and `X-Powered-By` removed.
- **Tokens and cookies:** access token (15 min) held in memory only; refresh token in a cookie `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth` with rotation and reuse detection (AUTH-02). Refresh and logout endpoints require a custom header (`X-Requested-With: WorkLens`) and a valid `Origin`, defeating CSRF. JWTs signed with an asymmetric key (ES256) from the key vault with `kid` and two active keys for rotation; clock skew 30 s.
- **Passwords:** ASP.NET Core Identity hasher with PBKDF2-HMAC-SHA512 at 600,000 iterations (OWASP), policy from CFG-03, breached-password check optional (k-anonymity API) behind a flag.
- **Secrets:** none in the repo or `appsettings.json`; User Secrets in development, Azure Key Vault (or platform secret store) in other environments, injected as environment variables; Data Protection keys persisted to the database encrypted with a vault key; gitleaks in CI and a pre-commit hook.
- **Input and data:** parameterised queries only (EF/Dapper parameters; no string-built SQL, enforced by banned-API and review); request size limits (Kestrel `MaxRequestBodySize` 1 MB, avatar uploads 2 MB with content sniffing and server-side re-encoding); HTML never rendered from data (React escaping, no `dangerouslySetInnerHTML`, ESLint rule `react/no-danger` error); CSV injection defence (RPT-07).
- **Dependencies:** lockfiles committed, versions pinned, Dependabot/Renovate weekly, `dotnet list package --vulnerable --include-transitive` and `npm audit --audit-level=high` as gates (PLT-13), SBOM per build, base images rebuilt monthly.
- **Transport and platform:** TLS 1.2+, HTTP redirects to HTTPS, SQL connection encrypted, least-privilege SQL logins (app: DML only; migration: DDL; audit table INSERT/SELECT only).

**Configuration keys.** `Cors:AllowedOrigins`, `Security:Headers:Csp`, `Security:Hsts:MaxAgeSeconds`, `Security:Jwt:SigningKeyId`, `Security:Cookies:SameSite` (Strict), `Security:Upload:MaxBytes` (2,097,152), `Security:BreachedPasswordCheck:Enabled`.

**Failure modes.** Origin list wrong: the SPA fails loudly in staging. CSP too strict for a library: caught in the Playwright smoke (console CSP violations fail the test). Key rotation: two keys valid during the overlap. Secret leaked: rotate via vault; gitleaks gate prevents commits.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S130 | Given an Origin not in the allow-list, then no `Access-Control-Allow-Origin` header is returned | Integration |
| PLT-S131 | Given any API response in Production, then it contains HSTS, nosniff, X-Frame-Options DENY, Referrer-Policy, Permissions-Policy, COOP, CORP and no `Server` header | Integration |
| PLT-S132 | Given the SPA host response, then the CSP header matches the approved policy and has no `unsafe-inline` | Integration |
| PLT-S133 | Given the refresh cookie, then it has HttpOnly, Secure, SameSite=Strict and Path=/api/v1/auth | Integration |
| PLT-S134 | Given a refresh request without the custom header or with a foreign Origin, then 403 | Integration |
| PLT-S135 | Given a JWT signed with an unknown `kid` or expired beyond 30 s skew, then 401 | Unit |
| PLT-S136 | Given a password hash, then it uses PBKDF2-HMAC-SHA512 with 600,000 iterations | Unit |
| PLT-S137 | Given an SQL injection payload in a filter value, then it is treated as data and returns no extra rows | Integration |
| PLT-S138 | Given an avatar upload that is an HTML file renamed .png, or over 2 MB, then rejected | Integration |
| PLT-S139 | Given the repository, then gitleaks finds no secrets and `appsettings.json` has no connection string password | Unit |
| PLT-S140 | Given `dangerouslySetInnerHTML` in source, then ESLint fails | Unit |
| PLT-S141 | Given the app SQL login, then it cannot UPDATE/DELETE the audit table or run DDL | Integration |

---

## PLT-18 Data retention, export and anonymisation on employee exit

**Purpose.** Keep the business history that reports and reviews need while minimising personal data of former employees and supporting data-subject requests. Priority P3.

**Design decision.**
- **On exit (EMP-03 deactivate with exit date):** account deactivated (never hard-deleted), all refresh tokens revoked, notifications and preferences scheduled for purge after 90 days, pending outbox mail to the person cancelled. Business records (logs, timesheets, blockers, audit) remain: reports keep historic hours (scenario 79).
- **Anonymisation job** (`EmployeeAnonymiseJob`, daily) after `Retention:EmployeeAnonymiseAfterYears` (default 7): replaces name, email, phone, avatar, address and notes with a stable pseudonym `Former employee #<n>`, removes credentials and sessions, scrubs `ActorLabel`/`EntityLabel` snapshots in audit rows and outbox/notification payloads, keeps ids so aggregations and FK integrity survive. It is **irreversible**, transactional per employee, idempotent and resumable, and writes an audit summary. A **legal hold** flag on the employee blocks it.
- **Data-subject export:** `POST /api/v1/employees/{id}/data-export` (permission `employees.manage`; assumption, no dedicated code) queues an async export (RPT-07 pipeline) producing a ZIP of JSON + CSV with the person's profile, logs, leaves, timesheets, blockers raised and preferences; audited; link valid 24 h.
- **Retention schedule** (config-driven): audit 7 years, soft-deleted rows purged after 1 year, notifications per NTF-01, sent outbox 30 d, dead letters 90 d, export files 24 h, application logs 30 d. Purges run in batches of 1,000 under the maintenance credential and write summary audit rows.
- Lawful basis and the retention/erasure trade-off are documented in the privacy notice; the "right to erasure" is satisfied by anonymisation where records must be kept (employment/accounting law).

**Configuration keys.** `Retention:EmployeeAnonymiseAfterYears` (7), `Retention:SoftDeletedPurgeDays` (365), `Retention:Audit:Years` (7), `Retention:Notifications:ReadDays` (90), `Retention:Outbox:SentDays` (30), `Retention:Outbox:DeadLetterDays` (90), `Retention:Export:Hours` (24), `Retention:BatchSize` (1000).

**Failure modes.** Job crash mid-employee: transaction rollback, retried next run. Legal hold forgotten: anonymisation blocked, listed on the admin dashboard. Anonymised person requested later: export returns pseudonymised data only. Reports after anonymisation: totals unchanged, names show the pseudonym.

| ID | Given / When / Then | Layer |
|---|---|---|
| PLT-S142 | Given an employee exits, then the account is deactivated, tokens revoked, and their historic logs still appear in reports | Integration |
| PLT-S143 | Given the retention threshold passes, when the job runs, then name, email, phone and avatar are replaced by the pseudonym and ids are unchanged | Integration |
| PLT-S144 | Given anonymisation, then audit `ActorLabel`s for that person are scrubbed but the rows remain | Integration |
| PLT-S145 | Given a legal hold, then the job skips the employee | Unit |
| PLT-S146 | Given the job fails midway for one employee, then that employee is unchanged and others proceed; a rerun completes it | Integration |
| PLT-S147 | Given a report spanning the exit, then totals are identical before and after anonymisation | Integration |
| PLT-S148 | Given a data export request by an admin, then a ZIP with the person's data is produced asynchronously and the request is audited | Integration |
| PLT-S149 | Given a user without `employees.manage`, then the data-export endpoint returns 403 | Integration |
| PLT-S150 | Given soft-deleted rows older than the retention days, then the purge job removes them in batches and writes a summary audit row | Integration |
