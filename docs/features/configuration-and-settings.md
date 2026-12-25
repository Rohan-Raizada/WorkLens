# CFG: Configuration (CFG-01 .. CFG-08)

Admin-owned reference data and application settings. Everything else (logs, timesheets, reports, calendar) reads from here, so the rules are strict: **never hard delete, never silently rewrite history, every change audited (ADT-02), every change invalidates the cache (PLT-09).**

## Module conventions

- **Reads of reference data** (categories, activity types, offices, effective settings) require only a signed-in user (`[Authorize]` with no permission). Dropdowns on every screen need them. This is an explicit exception to "every endpoint has a permission code"; the policy provider has a named `Authenticated` policy for it.
- **Writes** need the `*.manage` permission below. Authorisation is by permission, never role name.
- **Concurrency:** every mutable resource returns `ETag` (base64 `rowversion`); `PUT/POST` on an existing resource requires `If-Match`. Missing header: `428 PRECONDITION_REQUIRED`. Stale: `409 CONCURRENCY_CONFLICT` with `currentVersion` and the current resource in the body.
- **Codes** (`Code` fields) are `UPPER_SNAKE_CASE`, `^[A-Z][A-Z0-9_]{1,39}$`, unique, **immutable after create**. They are what code and reports key on; `Name` is display text.
- **Errors** are RFC 9457 ProblemDetails with `errorCode` (see PLT-02).
- **Shared components used:** [PageHeader], [DataTable], [FilterBar], [FormField], [PermissionGate], [EmptyState], [ConfirmDialog], [StatusBadge], [Tabs], [Toggle], [Toast].

---

## CFG-01 Work categories CRUD

### 1. Purpose
Admin maintains the list of work categories (Development, Bug Fixing, Testing, ...) used on task logs. Categories are deactivated, never deleted, so old logs keep their meaning (scenario 82).

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| List / read | authenticated | all |
| Create, edit, reorder, activate, deactivate | `categories.manage` | all |

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Work categories                                  [PermissionGate]     |
|                                                  ( + New category )  categories.manage
+------------------------------------------------------------------------------------+
| [FilterBar]  Search [ dev_____ ]   Status [ All v ]                                |
+------------------------------------------------------------------------------------+
| [DataTable]                                                                        |
|  #  | Code           | Name           | Status        | In use (logs) | Actions     |
|  ---+----------------+----------------+---------------+---------------+------------ |
|  1  | DEVELOPMENT    | Development    | [Active]      |        1,240  | Edit  Off   |
|  2  | BUG_FIXING     | Bug fixing     | [Active]      |          611  | Edit  Off   |
|  3  | LEARNING       | Learning       | [Active]      |          302  | Edit  Off   |
|  4  | BLOCKED_WAITING| Blocked/waiting| [Active][Sys] |           58  | Edit  --    |
|  9  | RESEARCH       | Research       | [Inactive]    |           40  | Edit  On    |
|  drag handle on # column reorders (sortOrder)        < 1 2 3 >  25 per page v      |
+------------------------------------------------------------------------------------+

 Dialog [FormField] x3 (create/edit):
 +----------------------------------------------+
 | New category                                 |
 | Code *        [ CODE_REVIEW_______ ] (locked on edit)
 | Name *        [ Code review ________ ]
 | Description   [ ____________________ ]
 | Sort order    [ 12 ]                         |
 |                      ( Cancel ) ( Save )     |
 +----------------------------------------------+
 Deactivate -> [ConfirmDialog]: "Existing logs keep this category. It will not be
 selectable for new logs. 302 logs use it."  ( Cancel ) ( Deactivate )
```
States: row with `[Sys]` badge cannot show the Off action if reserved.

### 4. Flow
```mermaid
flowchart TD
  A[Admin opens Categories] --> B{has categories.manage?}
  B -- no --> X[Read-only table, no actions]
  B -- yes --> C[Click New / Edit / Off]
  C --> D[Client validation]
  D -- invalid --> D1[Inline field errors]
  D -- valid --> E[API call with If-Match]
  E --> F{Server validation}
  F -- code or name duplicate --> G[409 CATEGORY_CODE_EXISTS / CATEGORY_NAME_EXISTS]
  F -- stale version --> H[409 CONCURRENCY_CONFLICT, show diff, reload]
  F -- reserved or last active --> I[422 CATEGORY_RESERVED / LAST_ACTIVE_CATEGORY]
  F -- ok --> J[Persist, audit row, invalidate cache]
  J --> K[Toast, refresh table]
```

### 5. Business rules and validations
1. `Code`: regex `^[A-Z][A-Z0-9_]{1,39}$`, unique (case-insensitive, including inactive). Immutable after create. Duplicate: `CATEGORY_CODE_EXISTS` (409).
2. `Name`: trimmed, 2-60 chars, unique case-insensitive among all categories. Duplicate: `CATEGORY_NAME_EXISTS` (409).
3. `Description`: optional, max 250 chars. `SortOrder`: integer 0-9999; ties broken by Name.
4. There is **no delete**. `DELETE /categories/{id}` is not routed; a request returns `405 METHOD_NOT_ALLOWED`. No FK is ever cascade-deleted from categories.
5. Deactivate: sets `IsActive=false`, `DeactivatedUtc`. Inactive categories are hidden from log/task pickers, **still resolved** for existing logs, and appear in reports with the suffix "(inactive)".
6. Creating a log/task with an inactive category: `CATEGORY_INACTIVE` (422). Editing an existing log that already has an inactive category keeps it unless the category field is changed.
7. At least one category must stay active: deactivating the last one returns `LAST_ACTIVE_CATEGORY` (422).
8. A category may carry a **Purpose** tag (`MEETING`, `BLOCKED_WAITING`, `KNOWLEDGE_SHARING`) that the engine recognises instead of a fixed code; see the CFG-01 addendum at the end of this file. A category holding a purpose cannot be deactivated (`CATEGORY_PURPOSE_IN_USE`).
9. **Not seeded.** No categories exist at install. The admin adds them here or loads the suggested set (the 11 categories from the brief plus Knowledge sharing, Knowledge transfer, Event organization and Blocked/waiting) through CFG-07, reviewing and renaming them first.
10. Reorder: `PUT /categories/reorder` takes the full ordered id list; ids must equal the existing set (`REORDER_SET_MISMATCH` 422). Applied in one transaction.
11. `UsageCount` is computed per request with a grouped count (not per-row query); capped at the list page size.
12. Every write emits an audit row (ADT-02) with old/new values and invalidates the `categories` cache key.

### 6. UI states
| State | Behaviour |
|---|---|
| Loading | [DataTable] skeleton rows (5) |
| Empty | [EmptyState] "No categories match" with Clear filters; if truly none: "Create your first category" CTA |
| Error | Inline [ErrorBanner] with traceId and Retry |
| Forbidden | No `categories.manage`: page loads read-only, "New", Edit, Off hidden by [PermissionGate]; direct write returns 403 |
| Partial | Usage count failed: column shows "-" with tooltip "unavailable", the rest still renders |

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/categories | authenticated | `includeInactive`, `q`, paging | `{items[{id,code,name,description,sortOrder,isActive,isReserved,usageCount}],page,...}` + ETag per item | VALIDATION_FAILED |
| GET | /api/v1/categories/{id} | authenticated | - | category, `ETag` | RESOURCE_NOT_FOUND |
| POST | /api/v1/categories | `categories.manage` | code, name, description?, sortOrder? | 201 + Office | VALIDATION_FAILED, CATEGORY_CODE_EXISTS, CATEGORY_NAME_EXISTS |
| PUT | /api/v1/categories/{id} | `categories.manage` | name, description, sortOrder; `If-Match` | 200 category | CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED, CATEGORY_NAME_EXISTS |
| POST | /api/v1/categories/{id}/deactivate | `categories.manage` | `If-Match` | 200 | CATEGORY_RESERVED, LAST_ACTIVE_CATEGORY, CONCURRENCY_CONFLICT |
| POST | /api/v1/categories/{id}/activate | `categories.manage` | `If-Match` | 200 | CONCURRENCY_CONFLICT |
| PUT | /api/v1/categories/reorder | `categories.manage` | `orderedIds[]` | 204 | REORDER_SET_MISMATCH |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S01 | Given an admin, when creating `CODE_REVIEW` / "Code review", then 201 and the item is listed active with an audit row | Integration |
| CFG-S02 | Given code `development` (lowercase), when creating, then 422 VALIDATION_FAILED on `code` | Unit |
| CFG-S03 | Given `DEVELOPMENT` exists, when creating `DEVELOPMENT` or a name differing only by case, then 409 CATEGORY_CODE_EXISTS / CATEGORY_NAME_EXISTS | Integration |
| CFG-S04 | Given an inactive category with code X, when creating X again, then 409 (inactive counts for uniqueness) | Integration |
| CFG-S05 | Given a category used by 302 logs, when deactivated, then logs still return it and reports label it "(inactive)" | Integration |
| CFG-S06 | Given an inactive category, when a developer creates a log with it, then 422 CATEGORY_INACTIVE | Integration |
| CFG-S07 | Given only one active category, when deactivating it, then 422 LAST_ACTIVE_CATEGORY | Unit |
| CFG-S08 | Given a category holding purpose BLOCKED_WAITING, when deactivating, then 422 CATEGORY_PURPOSE_IN_USE; renaming its Name succeeds | Unit |
| CFG-S09 | Given a DELETE request on a category, when sent by an admin, then 405 and no row changes | Integration |
| CFG-S10 | Given two admins editing the same category, when the second saves with a stale ETag, then 409 CONCURRENCY_CONFLICT with `currentVersion` | Integration |
| CFG-S11 | Given a PUT without `If-Match`, then 428 PRECONDITION_REQUIRED | Integration |
| CFG-S12 | Given a developer (no `categories.manage`), when POSTing, then 403 FORBIDDEN and no audit row; GET works | Integration |
| CFG-S13 | Given a reorder list missing one id, then 422 REORDER_SET_MISMATCH and order unchanged | Unit |
| CFG-S14 | Given the suggested category set was applied and an admin renamed `TESTING`, when the set is applied again, then no duplicates are created and the rename is preserved | Integration |
| CFG-S15 | Given a category change, when committed, then the `categories` cache entry is evicted and the next GET reflects it | Integration |
| CFG-S16 | Given a read-only user opens the page, then New/Edit/Off are not rendered, table renders | Component |
| CFG-S17 | Given a deactivate click, when confirmed, then the dialog showed the usage count and the row turns Inactive | Component |
| CFG-S18 | Given the code field in edit mode, then it is disabled; the submit payload does not contain `code` | Component |

---

## CFG-02 Activity types CRUD with flags

### 1. Purpose
Admin maintains company activity types (Learn and Code, Tournament, Offsite, Annual Day, ...) and their flags, which decide how events show up in utilization and billing. New types require no code change.

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| List / read | authenticated | all |
| Create, edit, activate, deactivate | `activitytypes.manage` | all |

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Activity types                              ( + New activity type )   |
+------------------------------------------------------------------------------------+
| [FilterBar] Search [______]  Bucket [ All v ]  Flags [ Any v ]  Status [ All v ]   |
+------------------------------------------------------------------------------------+
| [DataTable]                                                                        |
| Code             | Name              | Bucket   | Work | Mand. | NonBill | Status   |
| -----------------+-------------------+----------+------+-------+---------+--------- |
| LEARN_AND_CODE   | Learn and Code    | Learning |  Y   |   N   |    N    | [Active] |
| TOWN_HALL        | Town hall         | Company  |  Y   |   Y   |    Y    | [Active] |
| GAME_TOURNAMENT  | Game tournament   | Company  |  Y   |   N   |    Y    | [Active] |
| INTERVIEW        | Interviewing      | Meeting  |  Y   |   N   |    Y    | [Active] |
| SABBATICAL_TALK  | Sabbatical talk   | Company  |  N   |   N   |    Y    | [Inactive]
+------------------------------------------------------------------------------------+
 Dialog:
 | Code * [ HACKATHON_ ] (locked on edit)   Name * [ Hackathon ______ ]               |
 | Reporting bucket * ( ) Learning ( ) Company activity ( ) Meeting ( ) Other         |
 | Default work category [ LEARNING v ] (optional)                                    |
 | [Toggle] Counts as work   [Toggle] Mandatory   [Toggle] Non-billable               |
 | Default duration (min) [ 120 ]                                                     |
 | ! Editing flags applies to NEW logs only. Existing logs keep their snapshot.       |
 |                                                   ( Cancel ) ( Save )              |
```

### 4. Flow
```mermaid
flowchart TD
  A[Open dialog] --> B[Fill fields]
  B --> C{Editing flags on a type with logs?}
  C -- yes --> D[Show snapshot warning, require checkbox]
  C -- no --> E[Submit]
  D --> E
  E --> F{Server validation}
  F -- duplicate code/name --> G[409 ACTIVITY_TYPE_CODE_EXISTS / NAME_EXISTS]
  F -- unknown category --> H[422 CATEGORY_NOT_FOUND]
  F -- stale --> I[409 CONCURRENCY_CONFLICT]
  F -- ok --> J[Persist, audit, evict cache]
```

### 5. Business rules and validations
1. `Code` rule and immutability as CFG-01 rule 1; `ACTIVITY_TYPE_CODE_EXISTS` / `ACTIVITY_TYPE_NAME_EXISTS` (409). `Name` 2-60.
2. `ReportingBucket` enum is required: `Learning | CompanyActivity | Meeting | Other`. It drives the utilization split (RPT-03); the enum is code-defined, not admin-extensible. (Leave and Project are not selectable; they are derived.)
3. `DefaultWorkCategoryId` optional, must reference an **active** category, else `CATEGORY_NOT_FOUND` / `CATEGORY_INACTIVE` (422).
4. Flags `CountsAsWork`, `Mandatory`, `NonBillable` are independent booleans, default `true/false/true`. Contradiction check: `Mandatory=true` with `CountsAsWork=false` is rejected `ACTIVITY_FLAGS_INVALID` (422), because mandatory time that does not count as work would produce a negative utilization denominator effect.
5. **Snapshot rule (history safety):** when a work log is created from an activity or event, the resolved flags (`CountsAsWork`, `Mandatory` (type OR event flag), `NonBillable`, `ReportingBucket`) are copied onto the log. Changing flags later affects only logs created afterwards. No retroactive rewrite exists in the API.
6. `DefaultDurationMinutes`: 15-1440, multiple of 5; used only to prefill the event form.
7. Deactivate: same semantics as CFG-01 rule 5-6 (`ACTIVITY_TYPE_INACTIVE` on new events/logs). Active events of a type being deactivated keep working; only new events are blocked.
8. **Not seeded.** No activity types exist at install. The admin adds them here or loads the suggested set (the 14 types from the brief plus Knowledge transfer, Wellness and Self-learning) through CFG-07.
9. No delete route (405). Audit and cache rules as CFG-01 rule 12.

### 6. UI states
Loading skeleton; Empty [EmptyState] with CTA; Error banner + retry; Forbidden: read-only table, no dialogs; Partial: usage counts unavailable shown as "-". Dialog shows the snapshot warning only when `usageCount > 0`.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/activity-types | authenticated | `includeInactive`, `bucket`, `q`, paging | list with flags, usageCount, ETag | VALIDATION_FAILED |
| GET | /api/v1/activity-types/{id} | authenticated | - | item | RESOURCE_NOT_FOUND |
| POST | /api/v1/activity-types | `activitytypes.manage` | code, name, bucket, flags, defaultWorkCategoryId?, defaultDurationMinutes? | 201 | ACTIVITY_TYPE_CODE_EXISTS, ACTIVITY_TYPE_NAME_EXISTS, ACTIVITY_FLAGS_INVALID, CATEGORY_NOT_FOUND |
| PUT | /api/v1/activity-types/{id} | `activitytypes.manage` | mutable fields, `If-Match` | 200 | CONCURRENCY_CONFLICT, ACTIVITY_FLAGS_INVALID |
| POST | /api/v1/activity-types/{id}/deactivate | `activitytypes.manage` | `If-Match` | 200 | CONCURRENCY_CONFLICT |
| POST | /api/v1/activity-types/{id}/activate | `activitytypes.manage` | `If-Match` | 200 | CONCURRENCY_CONFLICT |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S19 | Given an admin, when creating `HACKATHON` with bucket CompanyActivity and flags (Y,N,Y), then 201 and flags persist | Integration |
| CFG-S20 | Given Mandatory=true and CountsAsWork=false, when saving, then 422 ACTIVITY_FLAGS_INVALID | Unit |
| CFG-S21 | Given a duplicate code or name (case-insensitive), then 409 with the matching error code | Integration |
| CFG-S22 | Given a type with default category that is inactive, then 422 CATEGORY_INACTIVE | Unit |
| CFG-S23 | Given an existing log created when `TOWN_HALL` was non-mandatory, when the type is later made mandatory, then the old log still has Mandatory=false and the utilization denominator for that week is unchanged | Integration |
| CFG-S24 | Given the type is made mandatory, when a new event log is created, then the log snapshot has Mandatory=true | Integration |
| CFG-S25 | Given event.Mandatory=true on a non-mandatory type, then the log snapshot Mandatory=true (OR rule) | Unit |
| CFG-S26 | Given a deactivated type, when creating a new event with it, then 422 ACTIVITY_TYPE_INACTIVE; existing events still load | Integration |
| CFG-S27 | Given `defaultDurationMinutes=7` or 1500, then 422 VALIDATION_FAILED | Unit |
| CFG-S28 | Given a non-admin POST, then 403 and no change | Integration |
| CFG-S29 | Given a stale ETag on PUT, then 409 CONCURRENCY_CONFLICT | Integration |
| CFG-S30 | Given the dialog opened on a type with usage > 0 and a flag changed, then Save is disabled until the snapshot warning is acknowledged | Component |
| CFG-S31 | Given the suggested activity-type set is applied twice, then 17 types exist, no duplicates | Integration |

---

## CFG-03 Application settings

### 1. Purpose
One admin screen for the tunable business limits: daily hour limit and warning, edit window, blocker escalation days, hours per day, week start, password policy, and the utilization strategy. Settings are typed, bounded and audited.

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| Read effective values (needed by log screen, timesheets, FE validation) | authenticated | all |
| Read full definitions with history, update | `settings.manage` | all |

Password policy values are readable by anyone (the change-password form needs them); nothing secret is stored here.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Application settings                              ( Discard ) ( Save all ) |
| [Tabs]  Work logs | Calendar | Blockers | Security | Reporting                     |
+------------------------------------------------------------------------------------+
| Work logs                                                                          |
|  [FormField] Daily hour limit (hard)      [ 24  ] h   range 1-24                   |
|  [FormField] Daily hour warning           [ 10  ] h   must be <= limit             |
|  [FormField] Edit window                  [ 7   ] days  0 = same day only          |
|  [FormField] Developers may self-assign tasks   [Toggle ON]                        |
+------------------------------------------------------------------------------------+
| Calendar  (effective-dated)                                                        |
|  [FormField] Hours per working day  [ 8.0 ]  Effective from [ 2027-01-04 ]         |
|  [FormField] Week starts on         ( ) Sunday (o) Monday ( ) Saturday  from [ date ]
|  History:  8.0 since 2026-01-01 | 7.5 since 2026-07-06                             |
+------------------------------------------------------------------------------------+
| Blockers:  Escalate after [ 2 ] working days                                       |
| Security:  Min length [ 12 ]  [x]Upper [x]Lower [x]Digit [x]Symbol                 |
|            Password history [ 5 ]  Max age days [ 0 ] (0 = never)                  |
| Reporting: Utilization strategy [ Project / available hours  v ]                   |
+------------------------------------------------------------------------------------+
| ! Unsaved changes (3)   Field errors shown inline, e.g. "Warning must be <= 24"    |
```

### 4. Flow
```mermaid
flowchart TD
  A[Open settings] --> B[GET definitions + values]
  B --> C[Edit fields, dirty tracking]
  C --> D[Save all]
  D --> E[Client validates ranges and cross-field rules]
  E -- invalid --> F[Inline errors, nothing sent]
  E -- valid --> G[PUT /settings batch with versions]
  G --> H{Server: all-or-nothing validation}
  H -- any invalid --> I[422 with per-key errors, nothing persisted]
  H -- stale version --> J[409 CONCURRENCY_CONFLICT, list stale keys]
  H -- ok --> K[Persist, effective-dated rows appended, audit, evict cache]
  K --> L[Toast Saved, refetch]
```

### 5. Business rules and validations
Settings are defined in code as `SettingDefinition` constants (key, type, default, min, max, `IsEffectiveDated`); the DB only stores values. Unknown keys: `SETTING_UNKNOWN` (422). Keys are never hard-coded strings elsewhere; consumers inject `ISettings` and read `SettingKeys.*`.

| Key | Type | Default | Range / rule |
|---|---|---|---|
| `worklog.dailyHourLimit` | decimal | 24 | 1-24, step 0.25. Exceeding on add/edit: `DAILY_LIMIT_EXCEEDED` |
| `worklog.dailyHourWarning` | decimal | 10 | 0.25-limit. Exceeding returns a warning, not an error |
| `worklog.editWindowDays` | int | 7 | 0-90; 0 = same day only |
| `task.selfAssignEnabled` | bool | true | consumed by TSK-04 |
| `blocker.escalationWorkingDays` | int | 2 | 1-30, counted as working days of the owner's office |
| `calendar.hoursPerDay` | decimal | 8 | 1-24, step 0.25; **effective-dated** |
| `calendar.weekStart` | enum | Monday | Sunday, Monday, Saturday; **effective-dated** |
| `security.password.minLength` | int | 12 | 8-64 |
| `security.password.requireUpper/Lower/Digit/Symbol` | bool | true | at least 3 of 4 must stay true: `PASSWORD_POLICY_TOO_WEAK` |
| `security.password.historyCount` | int | 5 | 0-24 |
| `security.password.maxAgeDays` | int | 0 | 0 or 30-365 |
| `reports.utilization.strategy` | enum | ProjectOverAvailable | registered strategy keys only (RPT-03) |

1. Cross-field: `dailyHourWarning <= dailyHourLimit`, else `SETTING_CROSS_FIELD_INVALID`.
2. Batch save is **atomic**: one invalid key rejects all. Response lists each failing key under `errors`.
3. Each setting row has its own `rowversion`; a stale key fails the batch with `CONCURRENCY_CONFLICT` listing the keys.
4. **Effective-dated settings** (`hoursPerDay`, `weekStart`) append a row `(key, value, effectiveFrom)`; they never update in place. `effectiveFrom` must be a Monday-or-week-start date on or after the start of the current week: `SETTING_EFFECTIVE_DATE_IN_PAST` (422). Readers call `ISettings.GetAsOf(key, workDate)` so past reports never change when hours per day changes. Locked (approved) timesheet weeks are therefore untouched.
5. Non-dated settings apply at write time only (a new edit window does not re-open already-locked logs).
6. Lockout thresholds (AUTH-05) and rate limits (PLT-10) are **not** in this screen: they live in `appsettings` so an admin account takeover cannot disable them. Decision recorded here to avoid scope creep.
7. Password policy changes do not force existing users to change; `maxAgeDays` is evaluated at login (AUTH-04).
8. Values are cached 5 min plus explicit eviction on save (PLT-09). All changes audited with old and new value; password-policy booleans audited as normal fields.

### 6. UI states
Loading: tab skeleton; Empty: n/a (defaults always exist); Error: banner + Retry, form disabled; Forbidden: non-admins have no route (403 page via [PermissionGate]); Partial: if the history call fails, the form still works and the History line shows "unavailable". Dirty state guards navigation with [ConfirmDialog].

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/settings/effective | authenticated | `asOf?` (date) | flat map of key to value | VALIDATION_FAILED |
| GET | /api/v1/settings | `settings.manage` | - | definitions, values, history, versions | - |
| PUT | /api/v1/settings | `settings.manage` | `[{key,value,version,effectiveFrom?}]` | 200 updated list | SETTING_UNKNOWN, SETTING_OUT_OF_RANGE, SETTING_CROSS_FIELD_INVALID, SETTING_EFFECTIVE_DATE_IN_PAST, PASSWORD_POLICY_TOO_WEAK, CONCURRENCY_CONFLICT |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S32 | Given defaults, when reading effective settings, then limit=24, warning=10, window=7, hoursPerDay=8, weekStart=Monday | Integration |
| CFG-S33 | Given warning=25 or limit=0, then 422 SETTING_OUT_OF_RANGE for that key | Unit |
| CFG-S34 | Given limit=8 and warning=10, then 422 SETTING_CROSS_FIELD_INVALID | Unit |
| CFG-S35 | Given a batch with one valid and one invalid key, then nothing is persisted | Integration |
| CFG-S36 | Given hoursPerDay changed 8 to 7.5 effective next Monday, when a report for last month runs, then it still uses 8 | Integration |
| CFG-S37 | Given effectiveFrom in a past week, then 422 SETTING_EFFECTIVE_DATE_IN_PAST | Unit |
| CFG-S38 | Given editWindowDays lowered from 7 to 3, then a log 5 days old becomes read-only and a log 2 days old stays editable | Integration |
| CFG-S39 | Given only 2 of the 4 password classes enabled, then 422 PASSWORD_POLICY_TOO_WEAK | Unit |
| CFG-S40 | Given an unknown key, then 422 SETTING_UNKNOWN | Unit |
| CFG-S41 | Given a developer calls PUT /settings, then 403 and no change; GET /effective works | Integration |
| CFG-S42 | Given two admins, the second saves a stale version, then 409 listing stale keys | Integration |
| CFG-S43 | Given a save, then an audit row holds key, old value, new value, actor | Integration |
| CFG-S44 | Given a save, then the next effective GET reflects it without waiting for cache expiry | Integration |
| CFG-S45 | Given hoursPerDay "7.3" (not a 0.25 step), then 422 | Unit |
| CFG-S46 | Given a dirty form, when navigating away, then a confirm dialog appears; Discard resets values | Component |
| CFG-S47 | Given warning > limit typed, then an inline error shows and Save sends no request | Component |
| CFG-S48 | Given strategy set to an unregistered key, then 422 SETTING_OUT_OF_RANGE | Unit |

---

## CFG-04 Offices and working calendar

### 1. Purpose
Define offices, each with an IANA time zone and a week-off pattern (for example Saturday and Sunday, or 2nd and 4th Saturday). Holidays (LVE-01) and expected hours (LVE-05) hang off offices (scenario 45).

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| List / read | authenticated | all |
| Create, edit, deactivate, change week-offs | `settings.manage` | all |

Assumption: the catalog has no `offices.manage`; `settings.manage` is reused (see cross-module notes).

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Offices and working calendar                  ( + New office )    |
+------------------------------------------------------------------------------------+
| [DataTable]                                                                        |
| Code   | Name        | Time zone          | Week-offs                | Staff | Status|
| -------+-------------+--------------------+--------------------------+-------+------ |
| NOIDA  | Noida       | Asia/Kolkata       | Sat (all), Sun (all)     |   84  | Active|
| PUNE   | Pune        | Asia/Kolkata       | Sat (2nd,4th), Sun (all) |   31  | Active|
| LONDON | London      | Europe/London      | Sat, Sun                 |    6  | Active|
+------------------------------------------------------------------------------------+
 Drawer: Edit office
 | Code * [ NOIDA ] (locked)  Name * [ Noida ]   Time zone * [ Asia/Kolkata v ] (locked
 |   once employees or logs exist)                                                    |
 | Hours per day override [ blank = use global ]                                      |
 | Week-off rules   effective from [ 2027-01-04 ]                                     |
 |   Mon [ ] Tue [ ] Wed [ ] Thu [ ] Fri [ ]                                          |
 |   Sat [x] occurrences ( ) all (o) 2nd,4th      Sun [x] occurrences (o) all        |
 | Preview next 6 weeks:  Sat 8 off | Sat 15 work | Sat 22 off | ...                  |
 |                                                       ( Cancel ) ( Save )          |
```

### 4. Flow
```mermaid
flowchart TD
  A[Admin edits office] --> B{Changing time zone?}
  B -- yes --> C{Employees or logs exist?}
  C -- yes --> D[422 OFFICE_TIMEZONE_LOCKED, suggest new office]
  C -- no --> E[Validate IANA id]
  B -- no --> E
  E -- unknown id --> F[422 TIMEZONE_INVALID]
  E -- ok --> G{Week-off change?}
  G -- yes --> H[Append rule set with effectiveFrom, no past weeks]
  G -- no --> I[Save fields]
  H --> I
  I --> J[Audit, evict calendar cache, recompute nothing historical]
```

### 5. Business rules and validations
1. `Code` as CFG-01 rule 1 (immutable, unique): `OFFICE_CODE_EXISTS` (409). `Name` 2-60 unique.
2. `TimeZoneId` is an IANA id validated against the server TZ database (`TimeZoneInfo`, with ICU on Linux); unknown: `TIMEZONE_INVALID` (422). Stored as the IANA id, never a UTC offset, so DST is handled by the platform (PLT-07).
3. Time zone is immutable once any employee is assigned or any log exists for the office: `OFFICE_TIMEZONE_LOCKED`. To move, create a new office and reassign employees (EMP-03).
4. Week-off rule: `{dayOfWeek, occurrences: All | [1..5]}`. At least 1 and at most 3 week-off days. A day cannot appear twice. Violations: `WEEKOFF_INVALID`. "5th occurrence" days that do not exist in a month are simply workdays.
5. Week-off rule sets are **effective-dated** (as CFG-03 rule 4): `effectiveFrom >= start of current week`. Expected hours for past dates are never recomputed.
6. `HoursPerDayOverride` optional, 1-24, step 0.25, effective-dated with the rule set. Resolution order for a date: office override, else global `calendar.hoursPerDay` as of that date.
7. Deactivate: blocked while any active employee belongs to it: `OFFICE_IN_USE` (409). Deactivated offices keep their holidays; they are hidden from pickers.
8. The last active office cannot be deactivated (`LAST_ACTIVE_OFFICE`). **No office exists at install**: the admin creates the first one (CFG-07, required step), and doing so assigns it to every employee that has no office. The form pre-fills the browser's time zone and Saturday and Sunday as week-offs, both editable.
9. Public read model `GET /calendar/week-offs?officeId&from&to` returns the resolved off-days (max range 366 days: `RANGE_TOO_LARGE`), consumed by LVE-05 which stays the single source of expected-hours logic.
10. DST: week-off resolution is by local `DateOnly`, so a 23- or 25-hour day does not change expected hours (expected hours are a configured number, not elapsed time).

### 6. UI states
Loading skeleton; Empty (first run) shows [EmptyState] "Add your first office" with the Setup link; Error banner; Forbidden: read-only table; Partial: staff counts unavailable shown "-". Preview panel shows "Pick an effective date" until valid.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/offices | authenticated | `includeInactive` | offices with current rule set, staffCount | - |
| POST | /api/v1/offices | `settings.manage` | code, name, timeZoneId, weekOffRules[], hoursPerDayOverride? | 201 | OFFICE_CODE_EXISTS, TIMEZONE_INVALID, WEEKOFF_INVALID |
| PUT | /api/v1/offices/{id} | `settings.manage` | name, timeZoneId?, hoursPerDayOverride?; `If-Match` | 200 | OFFICE_TIMEZONE_LOCKED, CONCURRENCY_CONFLICT |
| PUT | /api/v1/offices/{id}/week-offs | `settings.manage` | `effectiveFrom`, rules[]; `If-Match` | 200 | WEEKOFF_INVALID, SETTING_EFFECTIVE_DATE_IN_PAST |
| POST | /api/v1/offices/{id}/deactivate | `settings.manage` | `If-Match` | 200 | OFFICE_IN_USE, LAST_ACTIVE_OFFICE |
| GET | /api/v1/calendar/week-offs | authenticated | officeId, from, to | `[{date,isWeekOff}]` | RANGE_TOO_LARGE |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S49 | Given an admin, when creating PUNE with Asia/Kolkata and Sat(2nd,4th)+Sun, then the 2nd Saturday is off and the 1st is a workday | Unit |
| CFG-S50 | Given `Mars/Olympus`, then 422 TIMEZONE_INVALID | Unit |
| CFG-S51 | Given employees assigned, when changing the time zone, then 422 OFFICE_TIMEZONE_LOCKED | Integration |
| CFG-S52 | Given a week-off change effective next Monday, then last week's expected hours are unchanged and next week's follow the new rule | Integration |
| CFG-S53 | Given an effectiveFrom in the past, then 422 SETTING_EFFECTIVE_DATE_IN_PAST | Unit |
| CFG-S54 | Given week-off Sat 5th occurrence and a month with four Saturdays, then no day is off for that rule | Unit |
| CFG-S55 | Given 4 week-off days or a duplicate day, then 422 WEEKOFF_INVALID | Unit |
| CFG-S56 | Given active employees in an office, when deactivating, then 409 OFFICE_IN_USE | Integration |
| CFG-S57 | Given a single active office, when deactivating, then 422 LAST_ACTIVE_OFFICE | Unit |
| CFG-S58 | Given a London-located employee on the DST change day (23 h local day), then expected hours still equal the configured hoursPerDay | Unit |
| CFG-S59 | Given office override 7 and global 8, then expected hours for that office are 7 and for others 8 | Unit |
| CFG-S60 | Given a week-offs query spanning 400 days, then 422 RANGE_TOO_LARGE | Integration |
| CFG-S61 | Given a non-admin PUT, then 403 | Integration |
| CFG-S62 | Given the drawer with 2nd/4th Saturday chosen, then the 6-week preview marks exactly those Saturdays off | Component |
| CFG-S63 | Given the full CFG-04 flow in a browser: create an office, change week-offs, see the preview update | E2E |

---

## Where data lives (applies to every CFG feature)

| Kind | Lives in | Managed by | Examples |
|---|---|---|---|
| **Business vocabulary** (a list the business owns and may change) | Database, created in the UI | The matching `*.manage` permission, so any role can be given it in the role editor | Work categories, activity types, offices, holidays, leave types, blocker types, roles, teams, shared meeting templates |
| **Tunable values** | Database overrides on top of defaults defined in code (`SettingDefinition`) | `settings.manage` | Daily hour limit, edit window, escalation days |
| **Logic the code branches on** | Code (enums and constants) | Developers, through a release | Task statuses and transitions, blocker severity and status, timesheet states, day portions, `LeaveBehavior`, `ReportingBucket`, `CategoryPurpose`, permissions |

Rule of thumb: if the code has an `if` or `switch` on the value, it is an enum in code; if it is only a label or a bundle of flags that the code reads, it is data and an admin manages it. Nothing in the first group is seeded into a production database. A new installation starts empty (apart from the System Administrator role) and an administrator builds it up through the first-run setup (CFG-07), which can load **suggested sets** the admin reviews and edits first.

---

## CFG-05 Leave types (P1)

### 1. Purpose
Admins define the leave types the company offers (for example Casual, Sick, Earned, Comp-off, Work from home) and their rules, instead of a fixed list in code.

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| List, read | authenticated | all |
| Create, edit, activate, deactivate, set entitlements | `leavetypes.manage` | all |

### 3. Wireframe (route `/admin/leave-types`)
```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Leave types                                           [+ New leave type] |
| [DataTable]                                                                           |
| Name       Code     Behaviour      Approval  Balance  Days/year  Half-day  Status      |
| Casual     CASUAL   Standard       Yes       Yes      12         Yes       [Active]    |
| Sick       SICK     Standard       Yes       Yes      6          Yes       [Active]    |
| Comp-off   COMP_OFF Comp-off       Yes       Earned   -          Yes       [Active]    |
| Work from home  WFH Informational  No        No       -          No        [Active]    |
|                                                       Row actions: Edit | Deactivate  |
+--------------------------------------------------------------------------------------+
Edit drawer
| Name* [Casual]   Code* [CASUAL] (locked after create)   Behaviour* [Standard v]        |
| [x] Requires approval   [x] Deducts from balance   [x] Allow half days                |
| Annual entitlement (days) [12.0]  Effective from year [2027 v]   [Add yearly change]   |
| [ ] Allow negative balance   Reason required after [__] working days   Carry forward [__]|
| Entitlement history: 2026: 10.0 | 2027: 12.0                         [Cancel] [Save] |
```

### 4. Flow
```mermaid
flowchart TD
  A["Admin opens Leave types"] --> B["New or edit"]
  B --> C["Choose behaviour: Standard, Comp-off or Informational"]
  C --> D{"Valid for the behaviour?"}
  D -- no --> D1["422 with the conflicting flags"]
  D -- yes --> E["Save with If-Match, audit, invalidate cache"]
  E --> F["Leave application (LVE-02) and balances (LVE-04) use the new rules"]
```

### 5. Business rules and validations
1. `Code`: `^[A-Z][A-Z0-9_]{1,39}$`, unique, immutable (`LEAVE_TYPE_CODE_EXISTS`). `Name` 2 to 60 characters, unique case-insensitively.
2. `Behavior` is a code enum: `STANDARD`, `COMP_OFF` (earned through LOG-08, used through LVE-06), `INFORMATIONAL` (no approval, no balance, for example work from home). It is immutable once any leave exists for the type (`LEAVE_TYPE_BEHAVIOR_LOCKED`).
3. `INFORMATIONAL` forces `RequiresApproval = false` and `DeductsFromBalance = false` (`LEAVE_TYPE_FLAGS_CONFLICT` otherwise). `COMP_OFF` forces `DeductsFromBalance = true` and takes its balance from earned comp-offs, so no annual entitlement is allowed. At most one active `COMP_OFF` type exists (`LEAVE_TYPE_COMP_OFF_EXISTS`).
4. `AnnualEntitlementDays`: 0 to 366, steps of 0.5, **effective-dated by calendar year** (`effectiveFromYear >= current year`); past years are never rewritten.
5. `AllowNegativeBalance` (default false), `ReasonRequiredAfterDays` (null, or 1 to 30 working days), `CarryForwardDays` (0 to 366), `AllowHalfDay` (default true).
6. No delete. Deactivate hides the type from the apply form; existing leave keeps resolving the type and shows it as "(inactive)". Deactivating is allowed while pending requests exist, and those still follow the old rules until decided.
7. Setting values here replaces the old global settings `leave.balanceEnforced` per type: balance is enforced for a type exactly when `DeductsFromBalance` is true.
8. Every write is audited with old and new values and invalidates the `leave-types` cache key.

### 6. UI states
Loading skeleton; empty state "No leave types yet" with [Load suggested set] (CFG-07) and [New leave type]; error banner with Retry; forbidden: read-only table; stale: conflict banner.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/leave-types | authenticated | `includeInactive` | list with ETag | none |
| POST | /api/v1/leave-types | `leavetypes.manage` | code, name, behavior, flags, entitlements[] | 201 | LEAVE_TYPE_CODE_EXISTS, LEAVE_TYPE_FLAGS_CONFLICT, LEAVE_TYPE_COMP_OFF_EXISTS, VALIDATION_FAILED |
| PUT | /api/v1/leave-types/{id} | `leavetypes.manage` | fields, `If-Match` | 200 | LEAVE_TYPE_BEHAVIOR_LOCKED, LEAVE_TYPE_FLAGS_CONFLICT, CONCURRENCY_CONFLICT |
| POST | /api/v1/leave-types/{id}/deactivate and /activate | `leavetypes.manage` | `If-Match` | 200 | CONCURRENCY_CONFLICT |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S64 | Given a fresh install, when listing leave types, then the list is empty | Integration |
| CFG-S65 | Given valid input, when creating "Casual" with 12 days, then 201 and an audit row; a duplicate code or name gives LEAVE_TYPE_CODE_EXISTS | Integration |
| CFG-S66 | Given an INFORMATIONAL type with RequiresApproval true, then 422 LEAVE_TYPE_FLAGS_CONFLICT | Unit |
| CFG-S67 | Given an active COMP_OFF type, when creating a second, then LEAVE_TYPE_COMP_OFF_EXISTS | Unit |
| CFG-S68 | Given leave exists for the type, when changing behaviour, then LEAVE_TYPE_BEHAVIOR_LOCKED | Integration |
| CFG-S69 | Given an entitlement change for a past year, then 422; for next year it is stored and this year's balance is unchanged | Unit |
| CFG-S70 | Given entitlement 12.5 or 12.25, then 12.5 passes and 12.25 fails (step 0.5) | Unit |
| CFG-S71 | Given a deactivated type, then it is absent from the apply form, present on old leave as "(inactive)", and pending requests still approve | Integration |
| CFG-S72 | Given DeductsFromBalance true and entitlement 2, when a 3-day request is made, then LEAVE_INSUFFICIENT_BALANCE; with AllowNegativeBalance true it passes | Integration |
| CFG-S73 | Given ReasonRequiredAfterDays = 2, when a 3-day request has no reason, then LEAVE_REASON_REQUIRED; at 2 days it passes | Unit |
| CFG-S74 | Given a stale ETag, when saving, then CONCURRENCY_CONFLICT | Integration |
| CFG-S75 | Given a caller without leavetypes.manage, when writing, then 403; GET works for any signed-in user | Integration |
| CFG-S76 | Given the empty state, when pressing Load suggested set, then CFG-07 opens with the leave set preselected | Component |
| CFG-S77 | Given a custom role that holds leavetypes.manage only, when signing in, then the Leave types menu item shows and Categories does not | E2E |

---

## CFG-06 Blocker types (P1)

### 1. Purpose
Admins define the kinds of blocker people can raise (dependency, environment, access, and so on) and optionally who normally owns each kind.

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| List, read | authenticated | all |
| Create, edit, activate, deactivate, reorder | `blockertypes.manage` | all |

### 3. Wireframe (route `/admin/blocker-types`)
```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Blocker types                                        [+ New blocker type] |
| [DataTable]  Name               Code          Default owner team   Used   Status       |
|              Access             ACCESS        IT Support           14     [Active]     |
|              Environment        ENVIRONMENT   DevOps               9      [Active]     |
|              Review pending     REVIEW_PENDING (none)              31     [Active]     |
|              Drag the handle to reorder.                  Row actions: Edit | Deactivate |
+--------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A["Admin creates or edits a type"] --> B{"Valid and unique?"}
  B -- no --> B1["422 field errors"]
  B -- yes --> C["Save, audit"]
  C --> D["Raise blocker (BLK-01) offers the type and pre-selects its default owner team"]
```

### 5. Business rules and validations
1. `Code` `^[A-Z][A-Z0-9_]{1,39}$`, unique, immutable; `Name` 2 to 60 characters, unique.
2. `DefaultOwnerTeamId` optional, must be an active team (`TEAM_NOT_FOUND`); it only pre-fills the owner on the raise form, the user can change it.
3. No delete. Deactivate hides it from the raise form; existing blockers keep resolving it. Deactivating the last active type is allowed, but raising a blocker then returns `BLOCKER_TYPE_REQUIRED` with guidance to ask an administrator.
4. Reorder takes the full ordered id list (`REORDER_SET_MISMATCH`).
5. The escalation rules and reports use blocker **severity and age**, never the type, so changing types never changes escalation behaviour.
6. Audit every write; cache key `blocker-types`.

### 6. UI states
Loading skeleton; empty state with [Load suggested set] and [New blocker type]; error banner; forbidden read-only.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/blocker-types | authenticated | `includeInactive` | list with ETag | none |
| POST | /api/v1/blocker-types | `blockertypes.manage` | code, name, defaultOwnerTeamId? | 201 | BLOCKER_TYPE_CODE_EXISTS, TEAM_NOT_FOUND |
| PUT | /api/v1/blocker-types/{id} | `blockertypes.manage` | fields, `If-Match` | 200 | CONCURRENCY_CONFLICT |
| POST | /api/v1/blocker-types/{id}/deactivate and /activate | `blockertypes.manage` | `If-Match` | 200 | CONCURRENCY_CONFLICT |
| PUT | /api/v1/blocker-types/reorder | `blockertypes.manage` | ordered ids | 200 | REORDER_SET_MISMATCH |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S78 | Given a fresh install, when listing, then empty; raising a blocker returns BLOCKER_TYPE_REQUIRED | Integration |
| CFG-S79 | Given valid input, when creating, then 201 with audit; duplicate code or name gives BLOCKER_TYPE_CODE_EXISTS | Integration |
| CFG-S80 | Given a default owner team that is inactive or unknown, then TEAM_NOT_FOUND | Unit |
| CFG-S81 | Given a type with a default owner team, when opening the raise form, then the owner is pre-filled and editable | Component |
| CFG-S82 | Given a deactivated type, then it is hidden from the raise form but old blockers still show its name | Integration |
| CFG-S83 | Given a reorder list missing one id, then REORDER_SET_MISMATCH and the order is unchanged | Unit |
| CFG-S84 | Given two types, when escalation runs, then the same age and severity escalate regardless of type | Unit |
| CFG-S85 | Given a caller without blockertypes.manage, when writing, then 403 | Integration |
| CFG-S86 | Given a stale ETag, when saving, then CONCURRENCY_CONFLICT | Integration |

---

## CFG-07 First-run setup checklist and suggested sets (P1)

### 1. Purpose
A new installation contains no business data. This feature tells administrators what is missing, in what order, and lets them load **suggested sets** (lists the product recommends) which they review and edit before anything is saved. It replaces seeding.

### 2. Actors and permissions
| Action | Permission | Scope |
|---|---|---|
| See the checklist and the readiness banner | any holder of at least one of: `offices.manage`, `categories.manage`, `activitytypes.manage`, `leavetypes.manage`, `blockertypes.manage`, `holidays.manage`, `settings.manage`, `roles.manage`, `employees.manage` | all |
| Apply a suggested set | the permission of the thing it creates (a categories set needs `categories.manage`, and so on) | all |
| Read readiness status | authenticated (a boolean per blocking item, no details) | all |

Different people can finish different items, because each item is gated by its own permission. An admin who lacks one permission sees that item as "Needs someone with <permission>".

### 3. Wireframe (route `/admin/setup`, banner in the app shell)
```text
App shell banner (visible to holders of any setup permission):
[Alert warning] Setup incomplete: 2 required steps remain.   [Open setup]

+--------------------------------------------------------------------------------------+
| [PageHeader] Setup                                           Progress: 3 of 9 done    |
| Required to start logging time                                                        |
|  [x] 1. Add your first office (time zone and week-offs)         [Done]  Edit       |
|  [ ] 2. Add work categories                    [Load suggested set] [Add manually]    |
|  Recommended                                                                          |
|  [ ] 3. Add activity types (events, learning)  [Load suggested set] [Add manually]    |
|  [ ] 4. Add leave types and entitlements       [Load suggested set] [Add manually]    |
|  [ ] 5. Add blocker types                      [Load suggested set] [Add manually]    |
|  [ ] 6. Add this year's holidays                                      [Add holidays]  |
|  [ ] 7. Review settings (limits, edit window)                         [Open settings] |
|  [ ] 8. Create roles for your people                                  [Open roles]    |
|  [ ] 9. Create your first employee accounts                                   [Open employees]|
|  Item without permission: "Needs someone with leavetypes.manage"                      |
+--------------------------------------------------------------------------------------+
Suggested set dialog
| Suggested work categories (15)            [Select all] [Clear]                        |
| [x] Development  [x] Bug fixing  [x] Testing  [x] Learning  [x] Research  [ ] ...    |
| Rename before saving: click a name.  Already existing codes are skipped.              |
|                                                      [Cancel]  [Create 15 categories] |
```

### 4. Flow
```mermaid
flowchart TD
  A["Admin signs in"] --> B["GET /setup/status"]
  B --> C{"Blocking items missing?"}
  C -- yes --> D["Banner and checklist; log entry shows SETUP_INCOMPLETE to everyone else"]
  C -- no --> E["Banner hidden"]
  D --> F["Open an item"]
  F --> G{"Load a suggested set?"}
  G -- yes --> H["Preview, edit, deselect"]
  H --> I["POST apply with chosen codes, through the normal CRUD services in one transaction"]
  G -- no --> J["Create items one by one on the normal screens"]
  I --> B
  J --> B
```

### 5. Business rules and validations
1. **Blocking items** (log entry, timesheets and the expected-hours calculator return `SETUP_INCOMPLETE`, 409, until all are met): at least one active office, and at least one active work category. Everything else is **recommended** and degrades gracefully (an empty picker shows guidance and the Setup link for admins).
2. When the **first office** is created, every active employee that has no office is assigned to it in the same transaction (audited as one batch). From then on `officeId` is required when creating an employee.
3. Suggested sets are **constants in code** (`SuggestedSets`: categories, activity types, leave types, blocker types), versioned with the release. They are offered only through this feature and the empty states, never written automatically.
4. Applying a set creates rows through the same services and validators as manual creation, so every rule, audit entry and cache invalidation applies. Codes that already exist are skipped and reported (idempotent), nothing is overwritten.
5. The apply call is one transaction: all chosen items are created or none are. The chosen list is limited to codes that exist in the set (`SUGGESTED_CODE_UNKNOWN`) and to 100 items per call.
6. A suggested activity type that points to a default category is created only if that category exists or is in the same selection; otherwise the link is left empty and a warning is returned.
7. Suggested categories include the optional `Purpose` tags (CFG-01 addendum), which can be changed before saving.
8. Readiness is computed from live data on every call (no stored "setup done" flag), so deleting the last office or deactivating the last category re-opens the banner.
9. The readiness endpoint returns only booleans for non-admins, so no business data leaks.
10. Every applied set writes one audit row `SETUP_SET_APPLIED` with the set key and codes created, plus the normal per-row audits.

### 6. UI states
Loading skeleton; all-done state "Setup complete" with a link to each admin screen; error banner with Retry; items the caller cannot fix show the needed permission; the set dialog shows a spinner while saving and keeps selections on failure.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/setup/status | authenticated | none | `{ isReady, blockingMissing[], items[{key, required, done, canFix, neededPermission}] }` | none |
| GET | /api/v1/setup/suggested-sets | any setup permission | none | sets with items | PERMISSION_DENIED |
| POST | /api/v1/setup/suggested-sets/{setKey}/apply | permission of the set | `{ codes[] }`, `Idempotency-Key` | 200 `{ created[], skipped[], warnings[] }` | SUGGESTED_SET_UNKNOWN, SUGGESTED_CODE_UNKNOWN, PERMISSION_DENIED, VALIDATION_FAILED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S87 | Given a fresh install, when calling setup status, then isReady is false and blockingMissing lists office and category | Integration |
| CFG-S88 | Given no office, when a developer creates a work log, then 409 SETUP_INCOMPLETE; with an office and category it succeeds | Integration |
| CFG-S89 | Given the first office is created, when saved, then every employee without an office is assigned to it in one audited batch | Integration |
| CFG-S90 | Given an office already exists, when creating an employee without an office, then VALIDATION_FAILED (office required) | Unit |
| CFG-S91 | Given a holder of categories.manage only, when opening Setup, then category items are actionable and leave-type items say "Needs someone with leavetypes.manage" | Component |
| CFG-S92 | Given the suggested categories set, when applying 15 codes, then 15 categories exist, each audited, and the result lists created codes | Integration |
| CFG-S93 | Given 3 of the codes already exist, when applying, then those 3 are skipped and reported and nothing is overwritten | Integration |
| CFG-S94 | Given applying the same set twice, then the second call creates nothing (idempotent) and a repeated Idempotency-Key returns the first result | Integration |
| CFG-S95 | Given one chosen item fails validation, when applying, then nothing is created (single transaction) | Integration |
| CFG-S96 | Given a code that is not in the set, then SUGGESTED_CODE_UNKNOWN; more than 100 codes gives VALIDATION_FAILED | Unit |
| CFG-S97 | Given a caller without the set's permission, when applying, then 403 | Integration |
| CFG-S98 | Given an activity-type set whose default category does not exist, when applying, then the type is created without the link and a warning is returned | Unit |
| CFG-S99 | Given the user edits a name in the dialog before saving, then the created row carries the edited name and the original code | Component |
| CFG-S100 | Given the last active category is deactivated later, when opening any page, then the banner returns | Integration |
| CFG-S101 | Given a non-admin, when calling setup status, then only booleans are returned | Integration |
| CFG-S102 | Given a complete setup, when opening /admin/setup, then "Setup complete" shows with links to each admin screen | Component |

---

## CFG-01 addendum: category purpose (replaces reserved codes)

The engine must still recognise a few categories (for example idle time caused by a blocker). Instead of reserving fixed codes in a seed, a category carries an optional **Purpose** tag chosen by the administrator.

1. `Purpose` is a code enum: `GENERAL` (default), `MEETING`, `BLOCKED_WAITING`, `KNOWLEDGE_SHARING`. Each non-`GENERAL` value is used by at most one active category (`CATEGORY_PURPOSE_TAKEN`).
2. A category that holds a purpose cannot be deactivated until the purpose is moved to another category or cleared (`CATEGORY_PURPOSE_IN_USE`). Its name and code can be edited freely (code stays immutable).
3. Reports use the `BLOCKED_WAITING` category for "time lost to blockers" (RPT time-lost stat). If no category has that purpose the stat shows "Not configured" with a link to Setup for admins, and no idle-time log type is offered.
4. Wherever the old specs said "reserved category `BLOCKED_WAITING`/`MEETING`/`KNOWLEDGE_SHARING`" read "the category tagged with that purpose".

| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S103 | Given category A has purpose BLOCKED_WAITING, when tagging B with the same purpose, then CATEGORY_PURPOSE_TAKEN | Unit |
| CFG-S104 | Given a category holding a purpose, when deactivating, then CATEGORY_PURPOSE_IN_USE; after clearing the purpose it succeeds | Unit |
| CFG-S105 | Given no category has BLOCKED_WAITING, when opening the blocker report, then time lost shows "Not configured" and no error occurs | Integration |
| CFG-S106 | Given the purpose moves from A to B, when generating the time-lost stat, then B's minutes are used and A's are not | Integration |

---

## CFG-04 addendum: organization, offices and office-scoped roles (decision B12)

1. **Organization** is the top level (one per installation for now; the table and `organizationId` exist so a second can be added later). It owns offices, roles, categories, activity types, leave types and blocker types; those are shared by all offices.
2. **Offices** (this feature) own: time zone, week-offs, holidays, and the employees that belong to them. Every employee belongs to exactly one office; a transfer between offices is an effective-dated change recorded in the audit log.
3. **Office-scoped roles.** When a role is assigned to an employee (EMP-04) the assignment carries a **scope**: `ORGANIZATION` (all offices) or `OFFICES` (a chosen list). Only permissions that make sense per office (`employees.*`, `leaves.*`, `holidays.manage`, `events.*`, `reports.view.*`, `timesheets.*`) honour the office list; organization-level permissions (`roles.manage`, `categories.manage`, `activitytypes.manage`, `leavetypes.manage`, `blockertypes.manage`, `offices.manage`, `settings.manage`) are always organization-wide and cannot be given with an office scope (`ROLE_SCOPE_NOT_ALLOWED`).
4. **Creating HR under an office.** An administrator (or a user holding `employees.manage` for that office) creates the employee in the office, then assigns an HR role scoped to that office. That HR user sees and manages only that office's employees, leave, holidays and events. A user may hold several assignments (for example HR for office A and manager of a team in office B); their effective access is the union.
5. A caller cannot assign a role scope wider than their own (`ROLE_SCOPE_EXCEEDS_CALLER`) and cannot create an employee outside their offices (`EMP_OFFICE_FORBIDDEN`).
6. Deactivating an office with active employees is blocked (`OFFICE_HAS_EMPLOYEES`); the first-run setup (CFG-07) still requires one office.
7. `IOfficeScopeProvider` is resolved once per request and applied in the SQL predicate, never after the fact; out-of-scope ids return 404, as for all scopes.

| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S107 | Given an HR role scoped to office A, when listing employees, then only office A's employees appear | Integration |
| CFG-S108 | Given the same HR user, when opening an employee of office B by id, then 404 | Integration |
| CFG-S109 | Given a role with `roles.manage` assigned with an office scope, then 422 ROLE_SCOPE_NOT_ALLOWED | Unit |
| CFG-S110 | Given an HR user of office A, when assigning an organization-wide role, then 403 ROLE_SCOPE_EXCEEDS_CALLER | Unit |
| CFG-S111 | Given an HR user of office A, when creating an employee in office B, then 403 EMP_OFFICE_FORBIDDEN | Integration |
| CFG-S112 | Given a user who is HR for office A and a team manager in office B, then their access is the union of both | Integration |
| CFG-S113 | Given an office with active employees, when deactivating it, then OFFICE_HAS_EMPLOYEES | Unit |
| CFG-S114 | Given an HR user of office A, when adding a holiday, then it applies to office A only | Integration |
| CFG-S115 | Given an employee transferred from office A to B, then their expected hours use A's calendar before the effective date and B's after | Unit |
| CFG-S170 | Given employees without an office, when the first office is created, then they are assigned to it, and a second office with the same code is refused with OFFICE_CODE_EXISTS | Integration |
| CFG-S116 | Given the HR create-office-user flow in a browser: create employee in office A, assign HR role scoped to A, sign in as that user and see only office A | E2E |

---

## CFG-08 Feature switches (Application settings, Features tab)

**1. Purpose.** Let an administrator turn optional features on or off without a release.

**2. Actors and permissions.** Change: `settings.manage`. Reading which features are on: any signed-in user; the anonymous login page may read only `selfSignUp`.

**3. Wireframe** (route `/admin/settings`, tab "Features")

```text
| [PageHeader] Application settings                          ( Discard ) ( Save all ) |
| [Tabs]  Features | Work logs | Calendar | Blockers | Security | Reporting           |
| [Toggle OFF] Self sign-up          People can request an account; Admin/HR approves  |
| [Toggle ON ] Company events                                                          |
| [Toggle ON ] Leave                                                                   |
| [Toggle ON ] Blockers                                                                |
| [Toggle ON ] Timesheet approval    Off: a submitted week is approved at once         |
| Login, projects, tasks and work logs are always on.                                  |
```

**4. Flow**

```mermaid
flowchart TD
  A[Admin switches a feature off] --> B[Confirm dialog]
  B --> C[PUT /settings]
  C --> D{Open items block it?}
  D -- yes --> E[409 FEATURE_IN_USE with count]
  D -- no --> F[Saved, audited, cache evicted]
  F --> G[Menu and routes hidden, API answers FEATURE_DISABLED]
```

**5. Business rules and validations**

| Key | Default | Effect when off |
|---|---|---|
| `feature.selfSignUp.enabled` | false | AUTH-07 hidden and register refused |
| `feature.companyEvents.enabled` | true | Event screens and endpoints refused; logs already created stay in reports |
| `feature.leave.enabled` | true | No new leave requests; approved leave still reduces expected hours; holidays are unaffected |
| `feature.blockers.enabled` | true | No new blockers; cannot be turned off while any blocker is open (`FEATURE_IN_USE`) |
| `feature.timesheetApproval.enabled` | true | A submitted week is approved and locked at once; cannot be turned off while weeks await approval (`FEATURE_IN_USE`) |

1. Keys are `SettingDefinition` constants like every other setting (CFG-03): bounded, cached, audited, saved atomically.
2. The server enforces each switch. Hiding a menu is not enforcement. A disabled endpoint answers 403 `FEATURE_DISABLED`.
3. Turning a feature off never deletes data; turning it on again shows it as before.
4. A switch does not grant permissions: a user needs both the feature on and the permission.
5. Login, employees, projects, tasks and work logs have no switch.

**6. UI states.** Turning off asks for confirmation ([ConfirmDialog]). `FEATURE_IN_USE` shows the number of open items and keeps the toggle on.

**7. API.** Saved through `PUT /api/v1/settings` (CFG-03). `GET /api/v1/features/public` (anonymous) returns only `{ selfSignUp }`. Signed-in users read switches from `GET /api/v1/settings/effective`.

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| CFG-S117 | Given a fresh install, then self sign-up is off and the other four features are on | Integration |
| CFG-S118 | Given a feature off, when any of its endpoints is called with the right permission, then 403 FEATURE_DISABLED | Integration |
| CFG-S119 | Given a feature off, then its menu entries and routes are hidden | Component |
| CFG-S120 | Given a feature turned off and on again, then its earlier data is shown unchanged | Integration |
| CFG-S121 | Given a user without settings.manage, when changing a switch, then 403 and no change | Integration |
| CFG-S122 | Given a switch is changed, then an audit row holds key, old value, new value and actor | Integration |
| CFG-S123 | Given an open blocker, when blockers is turned off, then 409 FEATURE_IN_USE | Integration |
| CFG-S124 | Given a week awaiting approval, when timesheet approval is turned off, then 409 FEATURE_IN_USE | Integration |
| CFG-S125 | Given timesheet approval off, when a week is submitted, then it is approved and locked at once | Unit |
| CFG-S126 | Given leave off with approved leave, then expected hours for those days are still reduced | Unit |
| CFG-S127 | Given company events off, then time already logged from events still appears in reports | Integration |
| CFG-S128 | Given an anonymous caller, when reading public features, then only selfSignUp is returned | Integration |
| CFG-S129 | Given an admin switching a feature off, then a confirm dialog appears and Cancel sends no request | Component |
