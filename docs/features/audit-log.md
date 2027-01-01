# ADT: Audit (ADT-01 .. ADT-02)

The audit trail answers "who changed what, from what, to what, when, and through which request". It is written **in the same transaction as the change** (fail-closed), is append-only, and is read through one filterable viewer.

## Module conventions

### `AuditLog` record (one row per entity change or business event)
| Column | Notes |
|---|---|
| `Id` | GUIDv7 (time-ordered) |
| `OccurredUtc` | `TimeProvider.GetUtcNow()` |
| `ActorType` | `User | System | Anonymous` (enum) |
| `ActorId`, `ActorLabel` | user id and **name snapshot** (stays readable after rename/exit); system actors are labelled `job:BlockerEscalation`, `seed`, `migration` |
| `Action` | `AuditAction` enum, see 2.5 |
| `EntityType`, `EntityId`, `EntityLabel` | label snapshot, for example "Timesheet 2026-11-30 / Ravi N." |
| `ChangesJson` | `[{field, old, new}]`, only changed fields |
| `Reason` | free text where the action requires one (unlock) |
| `CorrelationId` | equals the request `traceId` (PLT-04); groups all rows of one request |
| `IpAddress`, `UserAgent` | from the request; UA truncated to 200 chars; null for jobs |
| `Source` | `Api | Job | Seed | Migration` |

### Shared components
[PageHeader], [FilterBar], [DateRangePicker], [DataTable], [Drawer], [EmptyState], [PermissionGate], [ExportButton], [StatusBadge], [Skeleton].

### Common error codes
`UNAUTHENTICATED`, `FORBIDDEN`, `VALIDATION_FAILED`, `AUDIT_RANGE_TOO_LARGE`, `AUDIT_NARROWER_FILTER_REQUIRED`, `INVALID_CURSOR`, `RESOURCE_NOT_FOUND`.

---

## ADT-01 Audit log viewer with filters

### 1. Purpose
Let admins and reviewers search and inspect the audit trail: filter by time, actor, entity and action; see a field-level diff; follow everything one request did.

### 2. Actors and permissions
`audit.view` (ADM, REV), scope **all**, strictly read-only: there is no write or delete endpoint for audit data at all. Export additionally needs `reports.export` (RPT-07 pipeline, report key `audit`). Priority P2.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Audit log                                       [ExportButton v]      |
+------------------------------------------------------------------------------------+
| [FilterBar]                                                                        |
|  [DateRangePicker 2026-12-14 - 2026-12-20]  (default last 7 days, max 92)          |
|  Actor [ type name... v ]  Entity type [ Timesheet v ]  Entity id [ ____________ ] |
|  Action [ Unlock, Approve v ]  Request id [ ______________ ]   ( Apply ) ( Reset ) |
+------------------------------------------------------------------------------------+
| [DataTable]  newest first                                                          |
|  When (your time zone) | Actor        | Action   | Entity                 | Summary  |
|  --------------------- +--------------+----------+------------------------+--------- |
|  20 Dec 14:32:10       | Meera Shah   | Unlock   | Timesheet wk 30 Nov    | 1 field  |
|  20 Dec 14:31:58       | Meera Shah   | Update   | WorkLog 9f2c..         | 3 fields |
|  20 Dec 09:00:00       | job:Escalate | Update   | Blocker API-42         | 2 fields |
|  19 Dec 17:05:44       | (anonymous)  | LoginFailed | -                   | -        |
|                                                   ( Load more )   50 per page v    |
+------------------------------------------------------------------------------------+
 Row click -> [Drawer]
 +----------------------------------------------------+
 | Unlock  Timesheet wk 30 Nov / Ravi N.              |
 | 20 Dec 2026 14:32:10 IST  (09:02:10 UTC)           |
 | Actor: Meera Shah  IP 10.0.4.12  Source: Api       |
 | Reason: "Correct leave entry"                      |
 | Field          Old        New                      |
 | Status         Approved   Unlocked                 |
 | Request id: 00-7c1f...   ( Show all in this request )  ( Entity history )          |
 +----------------------------------------------------+
 States: loading skeleton rows | empty: "No audit events match" | error banner + Retry
```

### 4. Flow
```mermaid
flowchart TD
  A[Open /admin/audit] --> B{audit.view?}
  B -- no --> X[403 page]
  B -- yes --> C[Apply default filter: last 7 days]
  C --> D[User sets filters]
  D --> E{range > 92 days?}
  E -- yes --> F[422 AUDIT_RANGE_TOO_LARGE]
  E -- no --> G{range > 31 days and no actor or entity filter?}
  G -- yes --> H[422 AUDIT_NARROWER_FILTER_REQUIRED]
  G -- no --> I[Keyset query on OccurredUtc, Id]
  I --> J[Return page + nextCursor]
  J --> K[Row click: load detail drawer]
  K --> L[Optional: filter by request id or entity history]
```

### 5. Business rules and validations
1. **Filters (AND):** `from`/`to` (dates in the **viewer's** office time zone, converted to the UTC half-open range `[from 00:00 local, to+1 00:00 local)`, DST-safe), `actorId`, `entityType` (enum list, never free text), `entityId` (GUID), `action[]` (enum list), `correlationId`, `source`. Unknown enum values: `VALIDATION_FAILED`.
2. **Defaults and limits:** default last 7 days; maximum range 92 days (`AUDIT_RANGE_TOO_LARGE`); a range over 31 days needs an `actorId` or `entityType`+`entityId` (`AUDIT_NARROWER_FILTER_REQUIRED`) to protect the database.
3. **Keyset pagination** on `(OccurredUtc DESC, Id DESC)` with an opaque cursor; page size default 50, max 100. No `COUNT(*)` is ever executed on this table; the API returns `hasMore`. A malformed cursor: `INVALID_CURSOR`. New inserts during browsing never shift pages.
4. **Indexes:** clustered `(OccurredUtc, Id)`; nonclustered `(EntityType, EntityId, OccurredUtc DESC)`, `(ActorId, OccurredUtc DESC)`, `(Action, OccurredUtc DESC)`, `(CorrelationId)`. Table partitioned by month.
5. **Detail** (`GET /audit/{id}`) returns the diff, reason, request id, IP, user agent, UTC time. Masked fields display `***` (see ADT-02 rule 6). The viewer never renders raw JSON; values are escaped text.
6. **Drill-downs:** "Show all in this request" sets `correlationId`; "Entity history" sets entity type and id. Entity screens (timesheet, project, employee) show a History link only inside a [PermissionGate] for `audit.view`.
7. **Time display:** table shows the viewer's local time with UTC in the tooltip/drawer.
8. **Export:** through RPT-07 (`reports.export` + `audit.view`), max 100,000 rows (`EXPORT_TOO_LARGE` above), CSV-injection protected, itself audited as `AuditExported`.
9. **Read-only guarantee:** `POST/PUT/PATCH/DELETE` on `/audit*` return 405; the app's database login has `INSERT, SELECT` only on `dbo.AuditLog`.
10. REV can see everything an admin can (organisation-wide read), including personal data inside diffs; this is an accepted trade-off of the catalog and is noted for the privacy review (PLT-18).
11. Performance: p95 under 500 ms for any allowed filter on 50 million rows (index-supported), verified in the nightly perf test.
12. Accessibility: table has captions, the drawer traps focus and closes with Escape; the diff table uses real headers.

### 6. UI states
| State | Behaviour |
|---|---|
| Loading | skeleton rows; filters stay enabled |
| Empty | "No audit events match these filters" + Reset |
| Error | banner with traceId + Retry; filter state kept in the URL query string so a refresh restores it |
| Forbidden | 403 page; the sidebar entry hidden by [PermissionGate] |
| Partial | the label snapshot is missing for old rows: shows the id instead; `ChangesJson` too large: "Diff truncated" notice |

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/audit | `audit.view` | `from`, `to`, `actorId?`, `entityType?`, `entityId?`, `action[]?`, `correlationId?`, `source?`, `cursor?`, `pageSize?` | `{items[{id,occurredUtc,actorType,actorId,actorLabel,action,entityType,entityId,entityLabel,changeCount,source}],nextCursor,hasMore}` | AUDIT_RANGE_TOO_LARGE, AUDIT_NARROWER_FILTER_REQUIRED, INVALID_CURSOR, VALIDATION_FAILED |
| GET | /api/v1/audit/{id} | `audit.view` | - | full record with `changes[]`, `reason`, `correlationId`, `ip`, `userAgent` | RESOURCE_NOT_FOUND |
| POST | /api/v1/reports/audit/export | `audit.view` + `reports.export` | filters + format | 200 stream or 202 job (RPT-07) | EXPORT_TOO_LARGE, RATE_LIMITED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| ADT-S01 | Given a developer (no audit.view), when calling GET /audit, then 403 and no data | Integration |
| ADT-S02 | Given a reviewer, then the list loads and the page has no write controls | Component |
| ADT-S03 | Given filters entityType=Timesheet and action=Unlock, then only matching rows are returned, newest first | Integration |
| ADT-S04 | Given a range of 93 days, then 422 AUDIT_RANGE_TOO_LARGE | Unit |
| ADT-S05 | Given a 60-day range with no actor or entity filter, then 422 AUDIT_NARROWER_FILTER_REQUIRED; with actorId it succeeds | Unit |
| ADT-S06 | Given an Asia/Kolkata viewer filtering 20 Dec, then the UTC range is 19 Dec 18:30 to 20 Dec 18:30 and a 19 Dec 18:00 UTC row and a 20 Dec 18:45 UTC row are excluded while 19 Dec 18:45 UTC is included | Unit |
| ADT-S07 | Given 120 rows and page size 50, then three pages concatenate with no duplicate or missing row, even if 5 rows are inserted between page requests | Integration |
| ADT-S08 | Given a tampered or malformed cursor, then 422 INVALID_CURSOR | Unit |
| ADT-S09 | Given a record with a masked field, then the API returns `***` and never the stored value | Integration |
| ADT-S10 | Given POST, PUT or DELETE to /audit/{id}, then 405 and the row is unchanged | Integration |
| ADT-S11 | Given the app DB login, when attempting UPDATE or DELETE on AuditLog, then SQL Server denies it | Integration |
| ADT-S12 | Given "Show all in this request" on a row, then the filter correlationId shows exactly the rows written by that request | Integration |
| ADT-S13 | Given a diff with HTML in a value, then the drawer renders it as text | Component |
| ADT-S14 | Given filters applied then refresh, then filters are restored from the URL | Component |
| ADT-S15 | Given an export of 100,001 rows, then 422 EXPORT_TOO_LARGE; an allowed export writes an AuditExported entry | Integration |
| ADT-S16 | Given an admin opens a timesheet and follows History, then the viewer lands pre-filtered on that entity | E2E |

---

## ADT-02 Audit capture on every write

### 1. Purpose
Guarantee that every create, update and delete of business data, and every security- or approval-relevant action, leaves an immutable row with actor, old values and new values, without developers having to remember to log it.

### 2. Actors and permissions
System feature (no screen). Producers: every write path through EF Core (automatic), plus explicit business events via `IAuditWriter`. Permission to **read** is `audit.view` (ADT-01). No user can write, edit or delete audit rows. Scope: all.

### 3. Sequence diagram (no screen)
```mermaid
sequenceDiagram
  participant C as Controller / Job
  participant S as Application service
  participant X as DbContext.SaveChangesAsync
  participant I as AuditSaveChangesInterceptor
  participant DB as SQL Server
  C->>S: command (timesheet unlock, reason)
  S->>X: change entities, SaveChangesAsync
  X->>I: SavingChangesAsync(ChangeTracker)
  I->>I: for each Added/Modified/Deleted IAuditable entity: diff OriginalValues vs CurrentValues, apply mask and ignore rules
  I->>I: resolve actor (ICurrentUser or SystemActor), correlationId, ip
  I->>X: add AuditLog rows to the same context
  X->>DB: BEGIN, business rows + audit rows, COMMIT
  alt audit insert fails
    DB-->>X: error, whole transaction rolls back
    X-->>S: exception (business change not applied)
  else ok
    DB-->>S: success
  end
  S->>S: explicit event (Unlock with reason) via IAuditWriter.Write(...)
  Note over S,DB: explicit events join the same unit of work
```

### 4. Flow
```mermaid
flowchart TD
  A[SaveChanges called] --> B[Interceptor scans ChangeTracker]
  B --> C{Entity audited? IAuditable and not NotAudited}
  C -- no --> Z[Skip]
  C -- yes --> D{Entry state}
  D -- Added --> E[Action Create, new values only]
  D -- Modified --> F{IsDeleted flipped?}
  F -- false to true --> G[Action Delete]
  F -- true to false --> H[Action Restore]
  F -- no --> I[Action Update, changed fields only]
  D -- Deleted --> J[Action Delete, hard delete, old values]
  E --> K[Apply ignore and mask rules, truncate long text]
  G --> K
  H --> K
  I --> K
  J --> K
  K --> L{any changed audited field?}
  L -- no --> Z
  L -- yes --> M[Add AuditLog to same context]
  M --> N[Single transaction commit]
```

### 5. Business rules and validations
1. **Automatic capture for all entities** via `AuditSaveChangesInterceptor : SaveChangesInterceptor`. Every domain entity inherits `AuditableEntity` (implements `IAuditable`); opting out needs `[NotAudited]` and a justification comment; the allow-list is `OutboxMessage`, `Notification`, `RefreshToken`, `AuditLog` itself. An architecture test fails the build if a new entity is neither audited nor on the allow-list.
2. **Atomic and fail-closed:** audit rows are added to the same `DbContext` and committed in the same transaction as the change. If the audit insert fails, the business write fails. There is no "log and continue".
3. **Client-generated GUIDv7 keys** so `EntityId` is known for Added entities before the database round trip (no second save needed).
4. **Diff:** only fields whose original and current values differ; value comparison uses the property's value comparer; collections are audited as their own entities (join entities like `ProjectMember` produce their own Create/Delete rows). A save that changes nothing writes nothing.
5. **Ignore** (`[AuditIgnore]`): `RowVersion`, `UpdatedUtc`, `UpdatedBy`, computed columns. **Mask** (`[AuditMask]`): `PasswordHash`, token hashes, security stamps: the row records that the field changed with old/new = `***`.
6. Text values longer than 2,000 characters are truncated with a `truncated: true` marker; the whole `ChangesJson` is capped at 32 KB (`changesTruncated` flag), never failing the save.
7. **Soft delete** (`IsDeleted` false to true) is recorded as `Delete` with the full old values; restore as `Restore`. Hard deletes (rare, purge jobs) record `Delete` too.
8. **Actor:** `ICurrentUser` from the JWT (`sub`, name). Background jobs run under `SystemActor("job:<Name>")`; seed and migration code under `seed` and `migration`. A write with no actor throws `AUDIT_ACTOR_MISSING` in non-test code paths (no silent anonymous writes). Anonymous security events (failed login, password reset request) use `ActorType=Anonymous` and store only a **peppered SHA-256 of the identifier**, never the password and never an unknown user's typed email.
9. **Explicit business events** through `IAuditWriter.WriteAsync(AuditAction, entityType, entityId, reason?, details?)`, joined to the current unit of work. Catalog (`AuditAction` enum): `Create, Update, Delete, Restore, Login, LoginFailed, Logout, TokenReuseDetected, PasswordChanged, PasswordResetRequested, AccountLocked, RoleAssigned, RoleRemoved, LeaveApproved, LeaveRejected, TimesheetSubmitted, TimesheetApproved, TimesheetReturned, TimesheetLocked, TimesheetUnlocked, ReviewPackViewed, ReportExported, AuditExported`.
10. **Reason required** for `TimesheetUnlocked` and `Delete` of an approved-week log (validated by the service with `AUDIT_REASON_REQUIRED`, 1-500 chars).
11. **Bulk APIs are banned:** `ExecuteUpdate`/`ExecuteDelete` bypass the interceptor. `BannedSymbols.txt` plus an analyzer forbid them in Application/Domain; the only allowed uses are in an allow-listed `MaintenanceJobs` class that writes its own `Source=Job` summary audit row (count of rows, criteria).
12. **Immutability:** the application login has `INSERT, SELECT` on `dbo.AuditLog` only; retention purge runs under a separate maintenance credential via partition switching. No update/delete code path exists. Optional P3 hardening: a daily hash chain (`RowHash = SHA256(prevHash + canonical row)`) for tamper evidence.
13. **Retention:** `Audit:RetentionYears` default 7, minimum 1; older monthly partitions are archived to cold storage then dropped. Employee-exit anonymisation (PLT-18) replaces `ActorLabel`/`EntityLabel` PII but keeps the rows and ids.
14. **Not audited as rows:** reads (except `ReviewPackViewed`, `ReportExported`, `AuditExported`), authorisation denials (these go to structured logs at Warning with the correlation id, PLT-04), health checks.
15. **Performance:** interceptor overhead target under 5 ms per save for typical (under 20 entities) changes; audit rows are inserted in the same round trip using EF batching. Entities saved in loops are expected to batch their `SaveChanges`.
16. **Correlation:** `CorrelationId = Activity.TraceId` so one API request with several entity changes yields rows that join to logs and ProblemDetails `traceId`.

### 6. UI states
None (no screen). Operational visibility is through ADT-01 and DSH-03 (`alerts`). Failure mode surfaced to users: a failed audit insert yields a 500 `AUDIT_WRITE_FAILED` ProblemDetails and nothing is saved.

### 7. API
No HTTP endpoints. Internal contracts only:
| Contract | Used by | Permission |
|---|---|---|
| `AuditSaveChangesInterceptor` (registered on `AddDbContext`) | every write through EF Core | n/a |
| `IAuditWriter.WriteAsync(...)` | application services for business events | n/a, caller must already be authorised for the action |
| `ICurrentUser` / `SystemActor` | actor resolution | n/a |
Read access is ADT-01 (`audit.view`).

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| ADT-S17 | Given an employee's designation edited, then one Update row has only `designation` old and new, actor, correlation id and Source=Api | Integration |
| ADT-S18 | Given an entity created with GUIDv7 key, then a Create row exists with new values and the correct EntityId in the same commit | Integration |
| ADT-S19 | Given a work log soft-deleted, then a Delete row records the old values (not a field update of IsDeleted) | Integration |
| ADT-S20 | Given IsDeleted flipped back to false, then the action is Restore | Unit |
| ADT-S21 | Given a save that changes only RowVersion/UpdatedUtc, then no audit row is written | Unit |
| ADT-S22 | Given a password hash changed, then the row shows `***` for old and new and never the hash | Integration |
| ADT-S23 | Given the audit insert fails (forced), then the business change is rolled back and the API returns 500 AUDIT_WRITE_FAILED | Integration |
| ADT-S24 | Given a business exception after the service saved nothing, then no audit row is left over | Integration |
| ADT-S25 | Given a request that edits 3 entities, then 3 rows share the same CorrelationId equal to the response traceId | Integration |
| ADT-S26 | Given the blocker escalation job modifies a blocker, then ActorType=System, ActorLabel `job:BlockerEscalation`, Source=Job | Integration |
| ADT-S27 | Given a failed login for an unknown email, then an Anonymous LoginFailed row exists with only the peppered hash and no plaintext email | Integration |
| ADT-S28 | Given a timesheet unlock without a reason, then 422 AUDIT_REASON_REQUIRED and no unlock | Unit |
| ADT-S29 | Given a timesheet unlock with a reason, then a TimesheetUnlocked row has the reason and status old/new | Integration |
| ADT-S30 | Given a 5,000-character note edited, then the stored value is truncated at 2,000 with truncated=true and the save succeeds | Unit |
| ADT-S31 | Given a new entity class that is neither IAuditable nor allow-listed, then the architecture test fails | Unit |
| ADT-S32 | Given `ExecuteUpdate` used in the Application layer, then the analyzer/banned-symbol check fails the build | Unit |
| ADT-S33 | Given a write with no resolvable actor in a request scope, then AUDIT_ACTOR_MISSING is thrown | Unit |
| ADT-S34 | Given a ProjectMember added and removed, then Create and Delete rows exist for that join entity | Integration |
| ADT-S35 | Given a review pack viewed, then a ReviewPackViewed row exists with actor, employee and range | Integration |
| ADT-S36 | Given the maintenance purge, then it writes one summary row with the criteria and count, and uses the separate credential | Integration |
