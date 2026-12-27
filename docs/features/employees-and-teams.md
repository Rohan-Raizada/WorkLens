# EMP: Employees and teams

Features: EMP-01 .. EMP-07. Cross-module conventions (error envelope, 404-vs-403 scope rule, ETag concurrency, paging, audit, team scope) are in `authentication-and-session.md` section 0. Scenario IDs `EMP-Snn` are numbered across this file.

## Data used by this module

| Entity | Fields (limits) |
|---|---|
| Employee | `id`, `employeeCode` (system generated `EMP` + 5 digits, unique, immutable), `firstName` 1-50, `lastName` 1-50, `preferredName` 0-50, `email` max 254 unique case-insensitive, `phone` optional E.164 max 16, `designation` 0-100, `joiningDate` (DateOnly), `teamId` (one primary team), `managerId`, `officeId`, `status` (ACTIVE, INACTIVE), `mustChangePassword`, `roleIds[]` (>= 1), `avatarUrl`, `rowVersion`, soft-delete flags |
| Team | `id`, `name` 2-80 unique among non-deleted (case-insensitive), `description` 0-300, `leadId`, `isActive`, `rowVersion` |
| Role (managed in EMP-08) | `id`, `code`, `name`, `description`, `isSystem`, `permissionCodes[]`; created and edited by administrators in the Roles screen; only the protected System Administrator role exists at install |

Employees are never hard-deleted. "Delete" does not exist; deactivation is the lifecycle end (PLT-18 handles anonymisation later).

---

## EMP-01 Employee directory: search, filter, sort, paginate

**1. Purpose.** Find employees quickly and see who reports to whom, within the caller's data scope.

**2. Actors and permissions.** `employees.view`. Scope: manager = own team (`ITeamScopeProvider`), admin and reviewer = all. A caller without the permission gets 403; out-of-scope rows are simply absent and `GET /employees/{id}` on them returns 404.

**3. Wireframe** (route `/employees`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Employees                          [PermissionGate employees.manage]    |
|                                                  [ + New employee ] [ Import CSV (P3)]|
| [FilterBar]                                                                          |
| Search [ name, email or code...  ]  Team [All v]  Role [All v]  Status [Active v]    |
| Manager [All v]   [Clear filters]                       Showing 1-25 of 132          |
+--------------------------------------------------------------------------------------+
| [DataTable]                                                                          |
| Code     | Name (sort)      | Email              | Designation | Team  | Manager | St |
| EMP00012 | Asha Verma       | asha@acme.com      | Sr Engineer | Core  | R. Rao  | (A)|
| EMP00031 | Dev Patel        | dev@acme.com       | Engineer    | Core  | R. Rao  | (I)|
| EMP00044 | Mia Chen         | mia@acme.com       | QA Lead     | -     | -       | (V)|
|  (A)=[StatusBadge Active] (I)=[StatusBadge Inactive] (V)=[StatusBadge Password change pending]       |
| Row actions menu (gated): View | Edit | Deactivate | Reset password                    |
+--------------------------------------------------------------------------------------+
| Rows per page [25 v]                                  [< Prev] 1 2 3 ... 6 [Next >]  |
+--------------------------------------------------------------------------------------+
Empty: [EmptyState] "No employees match your filters"  [Clear filters]
Error: [ErrorState] "Could not load employees"  [Retry]
Loading: [Skeleton] 10 rows
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /employees"] --> B{"Has employees.view?"}
  B -- no --> B1["403 page"]
  B -- yes --> C["Read filters from URL query, GET /employees"]
  C --> D{"Response?"}
  D -- "400 VALIDATION_FAILED" --> D1["Reset invalid params, show toast"]
  D -- "5xx or network" --> D2["ErrorState with retry"]
  D -- 200 --> E{"items empty?"}
  E -- yes --> E1["EmptyState"]
  E -- no --> F["Render table"]
  F --> G["User changes filter, sort or page"]
  G --> H["Update URL, debounce search 300ms, refetch, cancel previous request"]
  F --> I["Click row"] --> J["Go /employees/{id}"]
```

**5. Business rules and validations**
1. Search: min 2 characters after trim, max 100; matches `firstName`, `lastName`, `preferredName`, `email`, `employeeCode` with a contains match, case-insensitive. Shorter -> `VALIDATION_FAILED` (client suppresses the call until 2 chars).
2. Filters: `teamId`, `roleId`, `managerId`, `status` (multi: ACTIVE, INACTIVE) plus the flag `passwordChangePending`. Default `status=ACTIVE`. Unknown enum -> `VALIDATION_FAILED`.
3. Sort whitelist: `employeeCode`, `name` (last then first), `email`, `designation`, `team`, `status`, `joiningDate`. Default `name:asc`. Stable secondary sort by `id`.
4. Paging per authentication-and-session.md conventions; `pageSize` > 100 -> `VALIDATION_FAILED`; page beyond last returns an empty `items` with correct `totalCount`.
5. Scope is applied in the query filter, never post-filtering in memory: manager sees direct reports plus members of teams led by them (and themselves). `totalCount` reflects scope.
6. Inactive employees are included only when `status` contains INACTIVE.
7. Response never includes password hashes, lock details (only `GET /employees/{id}` for `employees.manage`), or personal phone for callers without `employees.manage` (phone is returned only to `employees.manage` and self).
8. Row actions and header buttons are gated by `PermissionGate` on `employees.manage`.
9. Filters live in the URL (`?q=&teamId=&status=&page=&sort=`) so views are linkable and survive reload.
10. Roles filter and team filter options come from `GET /roles` (needs `employees.manage`) and `GET /teams`; a caller without `employees.manage` sees the Role filter hidden.

**6. UI states.** Loading skeleton; empty; error with retry; forbidden 403 page; concurrency n/a (read). Slow search shows inline spinner and keeps the previous rows (no flicker).

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/employees | `employees.view` | `q, teamId, roleId, managerId, status[], sort, page, pageSize` | paged `{ id, employeeCode, displayName, email, designation, team{id,name}, manager{id,name}, roles[], status }` | VALIDATION_FAILED, PERMISSION_DENIED |
| GET | /api/v1/teams | `employees.view` | `includeInactive` | list `{ id, name, leadId, memberCount }` | PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S01 | Given an admin-scope caller, when listing with defaults, then ACTIVE employees sorted by name, page size 25, correct totalCount | Integration |
| EMP-S02 | Given a manager with 3 direct reports and a led team of 4 (1 overlapping), when listing, then exactly 6 distinct employees plus self appear | Integration |
| EMP-S03 | Given a manager, when requesting GET /employees/{id} of someone outside their team, then 404 RESOURCE_NOT_FOUND | Integration |
| EMP-S04 | Given a caller without employees.view, when listing, then 403 PERMISSION_DENIED | Integration |
| EMP-S05 | Given search "as", when listing, then matches name, email and code; given "a" then VALIDATION_FAILED; given 101 chars VALIDATION_FAILED | Unit |
| EMP-S06 | Given status=INACTIVE, when listing, then only inactive employees return; given no status, inactive are excluded | Integration |
| EMP-S07 | Given sort=salary, when listing, then VALIDATION_FAILED; given sort=name:desc, then order reversed with stable ties | Integration |
| EMP-S08 | Given pageSize=101 then VALIDATION_FAILED; pageSize=100 ok; page beyond the end returns empty items with totalCount | Integration |
| EMP-S09 | Given a reviewer, when listing, then phone is null for all rows | Integration |
| EMP-S10 | Given a user without employees.manage, when the page renders, then New employee, Import and row Edit/Deactivate are absent | Component |
| EMP-S11 | Given typing "asha" quickly, when debounced, then only one request fires and the earlier in-flight request is aborted | Component |
| EMP-S12 | Given filters in the URL, when reloading, then the same filters, sort and page are restored | Component |
| EMP-S13 | Given zero matches, when rendered, then the EmptyState with Clear filters is shown; clicking resets filters | Component |
| EMP-S14 | Given the API fails with 500, when rendered, then ErrorState with Retry; Retry refetches | Component |
| EMP-S15 | Given a manager account, when applying filter managerId of an out-of-scope manager, then result is empty, not an error and no leakage | Integration |

---

## EMP-02 Create employee account with credentials

**1. Purpose.** An administrator or HR user creates an employee account directly. The system issues a **temporary password**; the person signs in on the normal login page with their email and that password and is asked to choose their own password at once. Anyone may change their password again at any time (AUTH-04). Self sign-up is a separate, optional path that is off by default (AUTH-07, decision B1).

**2. Actors and permissions.** `employees.manage`. An organization-wide holder (administrator) can create in any office; an office-scoped holder (for example HR for one office) can create only in their own offices (`EMP_OFFICE_FORBIDDEN`, CFG-04 addendum).

**3. Wireframe** (route `/employees/new`; the same `[EmployeeForm]` is reused by EMP-03 edit)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] New employee  Breadcrumb: Employees > New |
+--------------------------------------------------------------------------------------+
| [FormField] First name *  [____________] (50)   [FormField] Last name * [__________]  |
| [FormField] Email *       [______________________@______]  (this is the login id)     |
| [FormField] Phone         [+91__________]       [FormField] Designation [__________]  |
| [FormField] Joining date *[ 2026-12-21 ]        [FormField] Office *  [Pune v]        |
| [FormField] Team          [Select team v]       [FormField] Reporting manager         |
|                                                 [Search active employees v]           |
| [FormField] Roles *       (list from GET /roles; shown with permission count)         |
| Temporary password   (o) Generate for me   ( ) I will type one [__________] [show]    |
| [Alert info] The person must change this password the first time they sign in.        |
|                                                    [Cancel]  [Create account]         |
+--------------------------------------------------------------------------------------+
After creating (shown once, never retrievable again):
| [Dialog] Account created for Asha Rao                                                 |
| Login: asha@acme.com    Temporary password: Kq7-vMx2-Rt9b   [Copy] [Print]            |
| Give this to the employee securely. It cannot be shown again; use Reset password.     |
|                                                                        [Done]         |
Duplicate email: field error "An employee with this email already exists."
```

**4. Flow**

```mermaid
flowchart TD
  A["Admin or HR fills the form"] --> B{"Client validation ok?"}
  B -- no --> B1["Inline errors"]
  B -- yes --> C["POST /employees (Idempotency-Key)"]
  C --> D{"Server validation and office scope?"}
  D -- "email taken" --> D1["409 EMP_EMAIL_DUPLICATE"]
  D -- "bad manager/team/role/office" --> D2["400, 403 or 409 with code"]
  D -- "password violates policy" --> D3["422 AUTH_PASSWORD_POLICY"]
  D -- ok --> E["Transaction: create employee ACTIVE with mustChangePassword, hash, roles, manager window, audit"]
  E --> F["201 with the temporary password once"]
  F --> G["Admin hands it to the employee"]
  G --> H["Employee signs in on /login"]
  H --> I["Forced to /change-password (AUTH-04), chooses own password"]
  I --> J["Normal access with their roles"]
```

**5. Business rules and validations**
1. `firstName`, `lastName` required, trimmed, 1-50 chars, no control characters. `email` required, valid format, <= 254, stored lower-cased, unique among all employees including inactive and soft-deleted (`EMP_EMAIL_DUPLICATE`). It is the login id.
2. `joiningDate` required; not earlier than 1990-01-01 and not later than today + 365 days (`EMP_JOINING_DATE_INVALID`).
3. `roleIds` >= 1 and each must exist (`EMP_ROLE_INVALID`); the caller cannot assign a role or scope wider than their own (`ROLE_SCOPE_EXCEEDS_CALLER`), except that everyday work permissions (managing, assigning, moving and commenting on tasks, resolving blockers, approving leave and timesheets, unlocking timesheets) may be handed out by anyone who manages accounts, so Admin/HR can onboard Developers and Managers. Password reset follows the same rule.
4. `managerId` (optional) must be an ACTIVE employee, not self (`EMP_MANAGER_INVALID`); it opens the first `EmployeeManagerAssignment` window. `teamId` (optional) must be an active team (`EMP_TEAM_INVALID`). `officeId` is required (CFG-07 guarantees an office exists before employees can be created).
5. `phone` optional, matches `^\+[1-9]\d{6,14}$`.
6. `employeeCode` is system generated from a DB sequence; it is not accepted on input.
7. **Temporary password.** Default: the server generates a 12-character random password (cryptographically secure, satisfies the password policy). The creator may instead type one, which must satisfy the policy (`AUTH_PASSWORD_POLICY`). Either way the account is `ACTIVE` with `mustChangePassword = true`.
8. The password is returned **once** in the 201 response body and is never stored in plain text, logged, audited or put in the outbox. Only its hash is stored. Responses carrying it send `Cache-Control: no-store`.
9. The new password the employee chooses must differ from the temporary one (`AUTH_PASSWORD_REUSED`, AUTH-04 history rule). The temporary password expires after `auth.temporaryPasswordDays` days (default 7); after that login fails with the generic error and an admin must reset it.
10. Email is optional delivery only: when an email provider is configured (later), a "your account was created" notice (without the password) may be queued; nothing depends on it, so the local setup works with no provider.
11. `Idempotency-Key` makes a retried create return the original 201 (no duplicate) for 24 hours; the replay response **omits** the password and shows "already created, use Reset password".
12. Audit `EMPLOYEE_CREATED` with new values (email included, no password, no hash).
13. **Reset password** (`POST /employees/{id}/reset-password`, `employees.manage` within scope): generates a new temporary password, sets `mustChangePassword`, revokes all sessions, clears lockout, audits `EMPLOYEE_PASSWORD_RESET_BY_ADMIN`. Not allowed on yourself (use AUTH-04) (`EMP_CANNOT_RESET_SELF`). Limited to 10 per hour per admin (`RATE_LIMITED`).

**6. UI states.** Submitting: button disabled with spinner; double click guarded. The credentials dialog cannot be dismissed by clicking outside, only with Done, and warns if closed before copying. Error: field-level from `errors`, banner for non-field codes. Forbidden: 403 page. Unsaved changes: `[ConfirmDialog]` on cancel/navigation if dirty. Loading lookups: skeleton selects.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/employees | `employees.manage` | form fields + `roleIds[]`, `generatePassword` or `temporaryPassword`, `Idempotency-Key` | 201 `{ id, employeeCode, status:ACTIVE, temporaryPassword (once) }` | VALIDATION_FAILED, EMP_EMAIL_DUPLICATE, EMP_ROLE_INVALID, EMP_MANAGER_INVALID, EMP_TEAM_INVALID, EMP_JOINING_DATE_INVALID, EMP_OFFICE_FORBIDDEN, ROLE_SCOPE_EXCEEDS_CALLER, AUTH_PASSWORD_POLICY |
| POST | /api/v1/employees/{id}/reset-password | `employees.manage` | optional `temporaryPassword` | 200 `{ temporaryPassword (once) }` | RESOURCE_NOT_FOUND, EMP_CANNOT_RESET_SELF, EMP_NOT_ACTIVE, RATE_LIMITED, AUTH_PASSWORD_POLICY |
| GET | /api/v1/roles | `employees.manage` or `roles.manage` | none | list `{ id, code, name, permissionCount }` | PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S16 | Given valid input, when an admin creates an employee, then 201, status ACTIVE with mustChangePassword, EMP code generated, roles saved, the temporary password returned once, and audit EMPLOYEE_CREATED exists without any password | Integration |
| EMP-S17 | Given an email that differs only by case from an existing one (including an inactive employee), when creating, then 409 EMP_EMAIL_DUPLICATE | Integration |
| EMP-S18 | Given firstName of 50 and 51 chars, when creating, then 50 passes and 51 returns VALIDATION_FAILED | Unit |
| EMP-S19 | Given joiningDate = today+365 and today+366, when creating, then first accepted, second EMP_JOINING_DATE_INVALID | Unit |
| EMP-S20 | Given an empty roleIds, when creating, then VALIDATION_FAILED; a nonexistent role id gives EMP_ROLE_INVALID | Unit |
| EMP-S21 | Given an inactive manager or inactive team, when creating, then EMP_MANAGER_INVALID / EMP_TEAM_INVALID | Integration |
| EMP-S22 | Given a caller without employees.manage, when POSTing, then 403 PERMISSION_DENIED | Integration |
| EMP-S23 | Given the generated temporary password, when stored, then only a hash exists in the database, and it appears in no log line, audit row or outbox row | Integration |
| EMP-S24 | Given two identical POSTs with the same Idempotency-Key, when sent, then one employee exists and the second response omits the password | Integration |
| EMP-S25 | Given the new employee, when signing in on /login with email and temporary password, then login succeeds, the token carries pwd_change_required and every other endpoint returns AUTH_PASSWORD_CHANGE_REQUIRED | Integration |
| EMP-S26 | Given the forced change, when the employee submits a valid new password, then mustChangePassword clears, other sessions are revoked, and normal access works with the roles | Integration |
| EMP-S27 | Given a temporary password older than auth.temporaryPasswordDays, when signing in, then the generic AUTH_INVALID_CREDENTIALS and an admin reset restores access | Integration |
| EMP-S28 | Given the form is dirty, when Cancel is clicked, then ConfirmDialog appears; confirming discards | Component |
| EMP-S29 | Given a phone "12345", when typing, then inline error; "+919812345678" is valid | Unit |
| EMP-S151 | Given a typed temporary password that violates the policy, when creating, then 422 AUTH_PASSWORD_POLICY with violation codes | Unit |
| EMP-S152 | Given an admin resets an employee's password, then a new temporary password is returned once, old sessions are revoked, lockout cleared, and the next login forces a change | Integration |
| EMP-S153 | Given an admin resets their own password through the employee screen, then EMP_CANNOT_RESET_SELF | Unit |
| EMP-S154 | Given the credentials dialog, when clicking outside, then it stays open; Copy puts the password on the clipboard and Done closes it | Component |
| EMP-S155 | Given an HR user scoped to office A, when creating an employee in office B, then 403 EMP_OFFICE_FORBIDDEN | Integration |
| EMP-S156 | Given the full flow in a browser: admin creates an account, the employee logs in with the temporary password, sets their own password, logs out and logs in again with it | E2E |
| EMP-S158 | Given a caller whose permissions do not cover a role, when assigning it to a new employee, then 403 ROLE_SCOPE_EXCEEDS_CALLER | Integration |
| EMP-S159 | Given an employee holding more permissions than the caller, when the caller resets their password, then 403 ROLE_SCOPE_EXCEEDS_CALLER | Integration |
| EMP-S160 | Given an Admin/HR caller, when creating a Developer or Manager account or resetting its password, then it is allowed | Integration |
| EMP-S161 | Given an Admin/HR caller, when assigning System Administrator, then 403 ROLE_SCOPE_EXCEEDS_CALLER | Integration |
| EMP-S30 | Given a 409 duplicate email, when returned, then the email field shows the message and focus moves to it | Component |
| EMP-S31 | Given the full flow, when the admin creates and the employee accepts, then the employee becomes ACTIVE and can sign in | E2E |

---

## EMP-03 Edit, deactivate and reactivate employee

**1. Purpose.** Maintain employee data and manage the end/restart of employment without losing history.

**2. Actors and permissions.** `employees.manage` (scope all). Viewing detail needs `employees.view` (scope as EMP-01).

**3. Wireframe** (route `/employees/{id}`; detail with edit mode)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Asha Verma  [StatusBadge Active]   EMP00012                             |
|  actions: [Edit] [Deactivate v]   (gated: employees.manage)                          |
+--------------------------------------------------------------------------------------+
| Tabs: [Details] [Roles and manager] [Direct reports] [Activity (audit, ADT-01)]      |
| Details                                                                              |
|  Email          asha@acme.com          Phone        +91 98xxxxxx12                   |
|  Designation    Sr Engineer            Joined       2024-03-11                       |
|  Team           Core                   Office     Pune                             |
|  Locked until   - (shown to admins when set)                                         |
| [ConflictBanner] "This record changed. Reload to see the latest."  [Reload]          |
+--------------------------------------------------------------------------------------+
Deactivate dialog [ConfirmDialog]:
| Deactivate Asha Verma?                                                               |
| Reason * [ Left the company v ]  Last working day [ 2026-12-31 ]                     |
| Warnings: 4 open tasks stay assigned.  2 direct reports need a new manager:          |
|   Reassign reports to [Select manager v] *                                           |
| Signs them out everywhere. History and reports are kept.                             |
|                                              [Cancel]  [Deactivate]                  |
```

**4. Flow**

```mermaid
flowchart TD
  A["Admin opens detail, clicks Edit"] --> B["Form loaded with ETag"]
  B --> C["PUT /employees/{id} with If-Match"]
  C --> D{"Stale?"}
  D -- yes --> D1["409 CONCURRENCY_CONFLICT, ConflictBanner, keep user input"]
  D -- no --> E{"Valid?"}
  E -- no --> E1["400/409 with code"]
  E -- yes --> F["Save, audit old/new, if email changed revoke sessions"]
  G["Deactivate"] --> H{"Self? last admin? has active reports without reassignment?"}
  H -- self --> H1["409 EMP_CANNOT_DEACTIVATE_SELF"]
  H -- "last holder of employees.manage" --> H2["409 EMP_LAST_ADMIN"]
  H -- "reports and no reassignTo" --> H3["409 EMP_HAS_ACTIVE_REPORTS"]
  H -- ok --> I["Status INACTIVE, revoke all sessions, reassign reports, audit, notify manager"]
  J["Reactivate"] --> K{"Status INACTIVE?"}
  K -- no --> K1["409 EMP_NOT_INACTIVE"]
  K -- yes --> L["Status ACTIVE, new temporary password shown once, must change it"]
```

**5. Business rules and validations**
1. Editable fields: first/last/preferred name, email, phone, designation, joining date, team, office. Same limits as EMP-02. Roles and manager are changed only through EMP-04. `employeeCode` immutable.
2. Updates require `If-Match`; missing -> 428 `PRECONDITION_REQUIRED`; stale -> 409 `CONCURRENCY_CONFLICT`.
3. Changing email: uniqueness rule as EMP-02; revokes all the employee's sessions; sends a notice to the old address; the email is the login id, so the employee is told the new login id.
4. Deactivation request: `{ reason (enum RESIGNED, TERMINATED, CONTRACT_ENDED, OTHER), effectiveDate?, note 0-500, reassignReportsToId? }`. `effectiveDate` defaults to today; future dates are scheduled and executed by the background job (PLT-08) at 00:00 in the employee office time zone; until then the employee stays ACTIVE.
5. Cannot deactivate yourself (`EMP_CANNOT_DEACTIVATE_SELF`). Cannot deactivate or remove the last ACTIVE holder of `employees.manage` (`EMP_LAST_ADMIN`).
6. If the employee has ACTIVE direct reports, `reassignReportsToId` is required (active employee, not the one being deactivated, not a report of theirs in a cycle) else `EMP_HAS_ACTIVE_REPORTS`. Team lead role on teams is cleared and listed in the audit entry.
7. Open assigned tasks are not changed; the response returns `warnings: [{ code: "EMP_OPEN_TASKS", count }]` so the admin can ask managers to reassign. Pending leaves and timesheets stay with their approver chain (new manager).
8. Deactivation: status INACTIVE, all sessions revoked, cannot sign in (generic error), excluded from pickers (assignee, manager, members) but retained in all historical data and reports.
9. Reactivation: only INACTIVE -> ACTIVE with a fresh temporary password shown once (old password discarded) and `mustChangePassword`; roles retained (`EMP_NOT_INACTIVE` otherwise).
10. Detail exposes `lockedUntilUtc` only with `employees.manage`.
11. Audit `EMPLOYEE_UPDATED`, `EMPLOYEE_DEACTIVATED`, `EMPLOYEE_REACTIVATED` with old/new values.

**6. UI states.** Loading detail skeleton; 404 page when out of scope or missing; forbidden hides Edit/Deactivate; conflict banner with reload that keeps the form dirty values for comparison; dialog submit disabled until required fields set.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/employees/{id} | `employees.view` | none | 200 detail + ETag | RESOURCE_NOT_FOUND |
| PUT | /api/v1/employees/{id} | `employees.manage` | editable fields, `If-Match` | 200 detail | VALIDATION_FAILED, EMP_EMAIL_DUPLICATE, EMP_TEAM_INVALID, CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED |
| POST | /api/v1/employees/{id}/deactivate | `employees.manage` | `{ reason, effectiveDate?, note?, reassignReportsToId? }`, `If-Match` | 200 `{ status, warnings[] }` | EMP_CANNOT_DEACTIVATE_SELF, EMP_LAST_ADMIN, EMP_HAS_ACTIVE_REPORTS, EMP_MANAGER_INVALID, CONCURRENCY_CONFLICT |
| POST | /api/v1/employees/{id}/reactivate | `employees.manage` | none | 200 `{ status:ACTIVE, temporaryPassword (once) }` | EMP_NOT_INACTIVE |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S32 | Given an admin edits designation, when saving with the current ETag, then 200, new rowVersion, audit with old and new values | Integration |
| EMP-S33 | Given two admins edit the same employee, when the second saves with a stale ETag, then 409 CONCURRENCY_CONFLICT and the UI shows the ConflictBanner keeping input | Integration |
| EMP-S34 | Given no If-Match header, when updating, then 428 PRECONDITION_REQUIRED | Integration |
| EMP-S35 | Given email changed to an existing one, when saving, then 409 EMP_EMAIL_DUPLICATE; changed to a new one revokes sessions and notifies the old address | Integration |
| EMP-S36 | Given an admin deactivates their own account, when requested, then 409 EMP_CANNOT_DEACTIVATE_SELF | Unit |
| EMP-S37 | Given two admins who concurrently deactivate each other, when both run, then one succeeds and the other gets EMP_LAST_ADMIN (domain guard unit-tested with a stubbed holder count of 1) | Unit |
| EMP-S38 | Given an employee with 2 active reports and no reassignTo, when deactivating, then 409 EMP_HAS_ACTIVE_REPORTS; with a valid reassignTo the reports' manager changes and audit lists them | Integration |
| EMP-S39 | Given an employee with 4 open tasks, when deactivating, then success with warning EMP_OPEN_TASKS count 4 and tasks unchanged | Integration |
| EMP-S40 | Given deactivation, when the employee uses a refresh token or logs in, then both fail with generic errors | Integration |
| EMP-S41 | Given a deactivated employee, when listing assignee pickers and the default directory, then they are absent but their historic logs and reports still show their name | Integration |
| EMP-S42 | Given effectiveDate in the future, when requested, then status remains ACTIVE until the scheduler runs on that date | Integration |
| EMP-S43 | Given an INACTIVE employee, when reactivating, then status ACTIVE with a new temporary password shown once and mustChangePassword, and the old password no longer works; reactivating an ACTIVE employee gives EMP_NOT_INACTIVE | Integration |
| EMP-S44 | Given a manager out of scope, when GET detail, then 404; a user without employees.manage PUTs, then 403 | Integration |
| EMP-S162 | Given an account with more access than the caller, when editing, deactivating or reactivating it, then 403 ROLE_SCOPE_EXCEEDS_CALLER | Integration |
| EMP-S45 | Given a non-admin viewing detail, when rendered, then lockedUntilUtc and Edit/Deactivate are absent | Component |
| EMP-S46 | Given the deactivate dialog, when reports exist, then the reassign selector is required and submit disabled until chosen | Component |
| EMP-S47 | Given deactivation, when it completes, then the audit entry EMPLOYEE_DEACTIVATED contains reason, actor, and reassigned report ids | Integration |

---

## EMP-04 Assign role(s) and reporting manager

**1. Purpose.** Give an employee a role (which carries permissions) and set the reporting line, safely and auditably.

**2. Actors and permissions.** `employees.manage` (scope all). Roles themselves are created and edited in EMP-08 (`roles.manage`); this tab only assigns existing roles.

**3. Wireframe** (tab "Roles and manager" on `/employees/{id}`)

```text
+--------------------------------------------------------------------------------------+
| Roles and manager                                                                    |
| Roles *      [x] Developer (14 permissions)   [x] Manager (21)   [ ] Admin/HR (24)    |
|              [ ] Reviewer (9)       [Show effective permissions v]                   |
|   Effective permissions (read-only, union): employees.view, projects.manage, ...     |
| Reporting manager  [ Ravi Rao  (x) v ]   (search active employees; self excluded)    |
| [Alert warning] Removing a role removes its permissions within about a minute.        |
|                                               [Reset]  [Save changes]                 |
+--------------------------------------------------------------------------------------+
Errors: "At least one role is required."  "This would create a reporting loop."
        "The last administrator cannot lose employee management."
```

**4. Flow**

```mermaid
flowchart TD
  A["Admin edits roles and manager"] --> B["PUT /employees/{id}/roles and/or /manager with If-Match"]
  B --> C{"Roles empty?"}
  C -- yes --> C1["400 EMP_ROLES_REQUIRED"]
  C -- no --> D{"Removing employees.manage from last holder?"}
  D -- yes --> D1["409 EMP_LAST_ADMIN"]
  D -- no --> E{"Manager valid, active, not self, no cycle?"}
  E -- no --> E1["400 EMP_MANAGER_INVALID / 409 EMP_MANAGER_CYCLE"]
  E -- yes --> F["Save, bump permission version, audit"]
  F --> G["Affected user's next request: AUTH_TOKEN_STALE, refresh, new permissions"]
```

**5. Business rules and validations**
1. A user holds exactly one role; a second one is refused (`EMP_ONE_ROLE`). Permissions are computed server-side and cached keyed by permission version (cache TTL 60 s). A role can be marked "only one person" (CEO, CTO, Vice President); it is refused while an active person holds it (`EMP_ROLE_TAKEN`), also on reactivation.
2. At least one role is required (`EMP_ROLES_REQUIRED`); role ids must exist (`EMP_ROLE_INVALID`); duplicates in the request are ignored.
3. The last ACTIVE employee holding `employees.manage` cannot lose it by role removal (`EMP_LAST_ADMIN`).
4. `managerId` may be null (no manager). Otherwise: ACTIVE, not self (`EMP_MANAGER_INVALID`), and assigning must not create a cycle anywhere up the chain (`EMP_MANAGER_CYCLE`), checked by walking up to the root with a visited set (max depth 20).
5. The manager need not hold the Manager role (a role name is never checked); but the UI warns when the chosen manager lacks `leaves.approve` ("This manager cannot approve leave").
6. Changing the manager closes the open `EmployeeManagerAssignment` (`to` = effective date) and opens a new one, never overwriting history; the effective date may be today or in the past (up to the `employees.managerBackdateDays` setting). Changing roles or manager bumps `PermissionVersion` for that user, so existing access tokens become stale (AUTH-02 rule 6) and the user's team scope is recalculated on their next request.
7. A self-change of own roles is rejected (`EMP_CANNOT_CHANGE_OWN_ROLES`) to prevent privilege self-escalation and accidental lock-out.
8. Changing the manager does not retroactively alter submitted timesheets or approved leave; pending approvals move to the new manager (rule documented for LVE/TMS).
9. Audit `EMPLOYEE_ROLES_CHANGED` and `EMPLOYEE_MANAGER_CHANGED` with before/after lists; a notification goes to the affected employee.
10. Requests need `If-Match` (same as EMP-03).

**6. UI states.** Loading roles skeleton; saving disabled; conflict banner; forbidden hides the tab content with a read-only view for `employees.view` holders (roles listed, no controls).

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| PUT | /api/v1/employees/{id}/roles | `employees.manage` | `{ roleIds[] }`, `If-Match` | 200 `{ roles[], effectivePermissions[] }` | EMP_ROLES_REQUIRED, EMP_ROLE_INVALID, EMP_LAST_ADMIN, EMP_CANNOT_CHANGE_OWN_ROLES, CONCURRENCY_CONFLICT |
| PUT | /api/v1/employees/{id}/manager | `employees.manage` | `{ managerId \| null }`, `If-Match` | 200 `{ manager }` | EMP_MANAGER_INVALID, EMP_MANAGER_CYCLE, CONCURRENCY_CONFLICT |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S48 | Given an employee with one role, when another is chosen, then it replaces the first; two at once give EMP_ONE_ROLE | Integration |
| EMP-S49 | Given an empty role list, when saving, then 400 EMP_ROLES_REQUIRED | Unit |
| EMP-S50 | Given a duplicate role ids list, when saving, then stored once | Unit |
| EMP-S51 | Given two admins A and B who are the only active holders of employees.manage, when each concurrently removes the other's admin role, then exactly one succeeds and the other gets EMP_LAST_ADMIN (check runs under a serialisable/locked read) | Unit |
| EMP-S52 | Given an admin changes their own roles, when saving, then 409 EMP_CANNOT_CHANGE_OWN_ROLES | Unit |
| EMP-S53 | Given A manages B, when setting A's manager to B, then 409 EMP_MANAGER_CYCLE (also for a 4-level loop) | Unit |
| EMP-S54 | Given manager = self, inactive employee, or nonexistent id, when saving, then EMP_MANAGER_INVALID | Unit |
| EMP-S55 | Given managerId null, when saving, then the manager is cleared and no cycle check runs | Unit |
| EMP-S56 | Given a role change, when the affected user calls the API with the old token after cache TTL, then AUTH_TOKEN_STALE and the new permissions apply after refresh | Integration |
| EMP-S57 | Given a caller without employees.manage, when PUT roles, then 403 | Integration |
| EMP-S58 | Given the manager changed, when the employee has a pending leave, then the pending approval is visible to the new manager and not the old | Integration |
| EMP-S59 | Given a stale ETag, when saving roles, then CONCURRENCY_CONFLICT and no partial change | Integration |
| EMP-S60 | Given the chosen manager lacks leaves.approve, when selected, then the UI shows the warning but allows save | Component |
| EMP-S61 | Given a read-only viewer with employees.view, when opening the tab, then roles are listed without inputs | Component |
| EMP-S163 | Given a one-person role already held by an active employee, when giving it to another, then 409 EMP_ROLE_TAKEN | Integration |
| EMP-S62 | Given a 20-deep manager chain, when assigning at the top, then cycle detection terminates and gives the correct result | Unit |

---

## EMP-05 Teams: CRUD and membership

**1. Purpose.** Maintain teams (used for scoping, filters and reporting) and their members.

**2. Actors and permissions.** `teams.manage` (admin, all) for all changes and for the Teams screen. Reading team names for filters uses `employees.view` (EMP-01).

**3. Wireframe** (route `/teams`, `/teams/{id}`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Teams                                        [ + New team ]             |
| [FilterBar] Search [ ... ]  [ ] Show inactive                                        |
| [DataTable]  Name (sort) | Lead        | Members | Status          | Actions          |
|              Core Platform | Ravi Rao  | 8       | [StatusBadge A] | Open | Deactivate |
|              QA            | Mia Chen  | 4       | [StatusBadge A] | Open | Deactivate |
+--------------------------------------------------------------------------------------+
Team detail
| [PageHeader] Core Platform  (Lead: Ravi Rao)           [Edit] [Deactivate]            |
| Members (8)                        [ + Add members ]                                  |
| [DataTable] Name | Designation | Joined | Manager | [Remove]                          |
| Add members dialog: [multi-select search active employees]  Selected: Asha, Dev (2)   |
|   Note: "Dev Patel is in QA and will be moved."            [Cancel] [Add]             |
| Team form: Name * [________] (80)  Description [________] (300)  Lead [select v]      |
+--------------------------------------------------------------------------------------+
Empty team: [EmptyState] "No members yet"  [Add members]
```

**4. Flow**

```mermaid
flowchart TD
  A["Admin creates team"] --> B["POST /teams"]
  B --> C{"Name unique and lead active?"}
  C -- no --> C1["409 TEAM_NAME_DUPLICATE / 400 TEAM_LEAD_INVALID"]
  C -- yes --> D["Created, lead auto-added as member"]
  E["Add members"] --> F["POST /teams/{id}/members employeeIds"]
  F --> G{"All active, count <= 100?"}
  G -- no --> G1["400 with codes"]
  G -- yes --> H["Add each one, keeping their other teams"]
  I["Deactivate team"] --> J{"Has members?"}
  J -- yes --> J1["409 TEAM_HAS_MEMBERS"]
  J -- no --> K["IsActive false, soft state, audit"]
```

**5. Business rules and validations**
1. Name required, trimmed, 2-80 chars, unique among non-deleted teams case-insensitively (`TEAM_NAME_DUPLICATE`). Description 0-300.
2. Lead optional; if present must be an ACTIVE employee (`TEAM_LEAD_INVALID`) and is auto-added as a member. The lead need not be the members' reporting manager; team-scope logic uses both (authentication-and-session.md conventions).
3. An employee can be in several teams; adding someone keeps their other teams.
4. Add members: 1..100 ids per request; ids must be ACTIVE employees (`TEAM_MEMBER_INVALID`); already-member ids are skipped, not errors.
5. Removing a member sets their `teamId` to null. Removing the lead as a member also clears the lead (`TEAM_LEAD_CLEARED` warning in response).
6. A team with members cannot be deactivated (`TEAM_HAS_MEMBERS`). Deactivated teams are hidden from pickers; they can be reactivated (`PUT /teams/{id}` with `isActive=true`). Teams are never hard-deleted.
7. Changing team membership recalculates manager team scope on the next request (permission version is not bumped; scope is query-time).
8. Updates require `If-Match`; audit `TEAM_CREATED`, `TEAM_UPDATED`, `TEAM_MEMBERS_ADDED`, `TEAM_MEMBER_REMOVED`, `TEAM_DEACTIVATED`.
9. Member list supports paging and sort by name; max team size 500.

**6. UI states.** Loading, empty list (`[EmptyState]` "No teams yet", Create CTA for managers of teams), empty team, error with retry, forbidden 403 for non-admins on `/teams`, conflict banner on edit.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/teams | `employees.view` | `q, includeInactive, page` | paged teams | PERMISSION_DENIED |
| GET | /api/v1/teams/{id} | `employees.view` | none | team + lead + memberCount | RESOURCE_NOT_FOUND |
| POST | /api/v1/teams | `teams.manage` | `{ name, description?, leadId? }` | 201 team | TEAM_NAME_DUPLICATE, TEAM_LEAD_INVALID, VALIDATION_FAILED |
| PUT | /api/v1/teams/{id} | `teams.manage` | `{ name, description, leadId, isActive }`, `If-Match` | 200 team | TEAM_NAME_DUPLICATE, TEAM_LEAD_INVALID, TEAM_HAS_MEMBERS, CONCURRENCY_CONFLICT |
| GET | /api/v1/teams/{id}/members | `employees.view` | paging | paged employees | RESOURCE_NOT_FOUND |
| POST | /api/v1/teams/{id}/members | `teams.manage` | `{ employeeIds[] }` | 200 `{ added[], skipped[] }` | TEAM_MEMBER_INVALID, VALIDATION_FAILED |
| DELETE | /api/v1/teams/{id}/members/{employeeId} | `teams.manage` | none | 204 + warnings header | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S63 | Given a unique name and an active lead, when creating, then 201 and the lead is a member | Integration |
| EMP-S64 | Given name "core platform" vs existing "Core Platform", when creating, then 409 TEAM_NAME_DUPLICATE | Unit |
| EMP-S65 | Given name lengths 1, 2, 80, 81, when creating, then only 2 and 80 pass | Unit |
| EMP-S66 | Given an inactive employee as lead, when saving, then TEAM_LEAD_INVALID | Unit |
| EMP-S67 | Given 101 employee ids, when adding, then VALIDATION_FAILED; 100 passes | Unit |
| EMP-S68 | Given an employee in another team, when added, then they are in both teams and keep any lead role | Integration |
| EMP-S69 | Given an id already in the team, when added, then it appears in `skipped` and no error | Unit |
| EMP-S70 | Given the lead is removed as a member, when removing, then lead is cleared and warning TEAM_LEAD_CLEARED returned | Integration |
| EMP-S71 | Given a team with members, when deactivating, then 409 TEAM_HAS_MEMBERS; after members are removed it succeeds | Integration |
| EMP-S72 | Given a deactivated team, when opening pickers, then it is absent; reactivating restores it | Integration |
| EMP-S73 | Given a manager (employees.view only), when POST /teams, then 403; GET /teams returns 200 | Integration |
| EMP-S74 | Given two admins edit the same team, when the second uses a stale ETag, then CONCURRENCY_CONFLICT | Integration |
| EMP-S75 | Given a team is renamed, when historical reports render, then they show the current name while IDs stay stable | Integration |
| EMP-S76 | Given members added, when the manager scope is evaluated next, then the lead sees the new members in EMP-01 | Integration |
| EMP-S77 | Given the add dialog selects someone from another team, when rendered, then they can be added and no move warning appears | Component |
| EMP-S78 | Given a non-admin, when opening /teams, then the 403 page | Component |

---

## EMP-06 My profile (view, edit limited fields, change avatar)

**1. Purpose.** Let every user see their own record and edit a few non-sensitive fields and their avatar.

**2. Actors and permissions.** `profile.edit` for edits (all roles, scope self). Viewing own profile needs only authentication.

**3. Wireframe** (route `/profile`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] My profile                                                              |
| +--------------+  Asha Verma  (preferred: Ash)                 EMP00012  [Active]     |
| |   (avatar)   |  Sr Engineer - Core Platform - Pune                                  |
| |   [Change]   |                                                                      |
| |   [Remove]   |  Read-only (managed by HR): Email, Designation, Team, Manager, Roles,|
| +--------------+  Joined, Office       [PermissionGate hint: "Ask HR to change"]    |
| Editable                                                                             |
|  [FormField] Preferred name [ Ash ] (50)     [FormField] Phone [+91...] (E.164)      |
|                                               [Cancel] [Save]                        |
| Security:  [Change password ->]  Sessions: see AUTH-02 card                          |
| Avatar dialog: [Choose file] png/jpg/webp, max 2 MB, min 128x128   [Cancel] [Upload] |
+--------------------------------------------------------------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /profile"] --> B["GET /employees/me"]
  B --> C["Edit preferred name / phone"]
  C --> D["PUT /employees/me with If-Match"]
  D --> E{"Valid?"}
  E -- no --> E1["Field errors"]
  E -- yes --> F["Saved, shell header updates"]
  G["Choose avatar"] --> H{"Client check: type and size?"}
  H -- no --> H1["Inline error"]
  H -- yes --> I["POST /employees/me/avatar multipart"]
  I --> J{"Server checks magic bytes, size, dimensions"}
  J -- fail --> J1["400 EMP_AVATAR_INVALID"]
  J -- ok --> K["Re-encode, strip EXIF, store, return URL"]
```

**5. Business rules and validations**
1. Only `preferredName` (0-50) and `phone` (empty or E.164, <= 16) are editable; any other field in the body is rejected with `VALIDATION_FAILED` (strict binding, no mass assignment).
2. `GET /employees/me` always returns the caller's own record regardless of other scope rules; includes roles and effective permissions summary.
3. Avatar: PNG, JPEG or WebP only, verified by magic bytes (not extension or client MIME), size <= 2 MB, dimensions 128x128 to 4096x4096, otherwise `EMP_AVATAR_INVALID` with a reason sub-code (`TYPE`, `SIZE`, `DIMENSIONS`).
4. The server re-encodes to WebP 256x256 (center crop), strips metadata, stores under a random name; the previous avatar is deleted (soft reference removal) after the new one is saved.
5. Removing the avatar returns the initials fallback; the call is idempotent.
6. Avatar URLs are served with `Cache-Control` and a version query so changes show immediately; files are served from a non-executable store with `X-Content-Type-Options: nosniff`.
7. Updates require `If-Match`; audit `PROFILE_UPDATED` and `AVATAR_CHANGED`.
8. A user cannot edit another employee's profile through these endpoints; `{id}` variants belong to EMP-03.
9. Upload rate limit 10/hour/user.

**6. UI states.** Loading skeleton; saving; error banner; upload progress bar and cancel; conflict banner; offline disables Save.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/employees/me | authenticated | none | profile + ETag | AUTH_UNAUTHENTICATED |
| PUT | /api/v1/employees/me | `profile.edit` | `{ preferredName, phone }`, `If-Match` | 200 profile | VALIDATION_FAILED, CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED |
| POST | /api/v1/employees/me/avatar | `profile.edit` | multipart `file` | 200 `{ avatarUrl }` | EMP_AVATAR_INVALID, RATE_LIMITED |
| DELETE | /api/v1/employees/me/avatar | `profile.edit` | none | 204 | none |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S79 | Given any signed-in user, when GET /employees/me, then their own data returns including roles | Integration |
| EMP-S80 | Given a body containing "designation" or "roleIds", when PUT /employees/me, then VALIDATION_FAILED and nothing changes | Integration |
| EMP-S81 | Given preferredName of 50 vs 51 chars, when saving, then 50 passes, 51 fails | Unit |
| EMP-S82 | Given phone "+919812345678", "98123", "", when saving, then valid, invalid, cleared | Unit |
| EMP-S83 | Given a 2 MB and a 2 MB + 1 byte file, when uploading, then first accepted, second EMP_AVATAR_INVALID (SIZE) | Integration |
| EMP-S84 | Given an .exe renamed to .png, when uploading, then EMP_AVATAR_INVALID (TYPE) by magic bytes | Integration |
| EMP-S85 | Given a 100x100 image and a 128x128 image, when uploading, then DIMENSIONS rejected and accepted respectively | Unit |
| EMP-S86 | Given an uploaded JPEG with GPS EXIF, when stored, then the served file is 256x256 WebP with no EXIF | Integration |
| EMP-S87 | Given a replace of avatar, when saved, then the old file is no longer referenced and the shell shows the new one | Integration |
| EMP-S88 | Given DELETE avatar twice, when called, then both return 204 and the initials fallback shows | Integration |
| EMP-S89 | Given a stale ETag, when saving, then CONCURRENCY_CONFLICT | Integration |
| EMP-S90 | Given a user without profile.edit (hypothetical custom role), when saving, then 403 | Integration |
| EMP-S91 | Given the profile page, when rendered, then read-only fields are not inputs and show the "ask HR" hint | Component |
| EMP-S92 | Given an upload of the wrong type, when chosen, then the client shows an inline error and sends no request | Component |
| EMP-S93 | Given a successful save, when completed, then the shell header display name updates without reload | Component |

---

## EMP-07 Bulk import employees from CSV with a dry-run preview (P3)

**1. Purpose.** Onboard many employees at once: validate a CSV in a dry run, show row-level results, then commit exactly what was previewed.

**2. Actors and permissions.** `employees.manage` (scope all).

**3. Wireframe** (route `/employees/import`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Import employees          [Download template CSV]                       |
| Step 1 Upload      Step 2 Review      Step 3 Done                                    |
| [ Drop CSV here or Browse ]  UTF-8, max 1 MB, max 1000 rows                          |
|                                                                                      |
| Review (dry run):  Valid 96   Errors 4   Warnings 2         [ ] Skip invalid rows    |
| [DataTable] Row | Email           | Name        | Roles     | Result                   |
|             2   | a@acme.com      | Asha V      | DEV       | OK                       |
|             7   | bad@            | -           | DEV       | Error EMP_EMAIL_INVALID  |
|             9   | dev@acme.com    | Dev P       | DEV       | Error EMP_EMAIL_DUPLICATE|
|             11  | m@acme.com      | M C         | MGR       | Warning manager not found|
| [Download error report CSV]  [Back]  [ Import 96 employees ] (disabled  |
|                                            until Errors = 0 or Skip invalid ticked)   |
+--------------------------------------------------------------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["Upload CSV"] --> B["POST /employees/import?dryRun=true"]
  B --> C{"File checks: size, encoding, headers, row count?"}
  C -- fail --> C1["400 EMP_IMPORT_FILE_INVALID"]
  C -- ok --> D["Validate each row, no writes, store result under importId for 30 min"]
  D --> E["Show preview"]
  E --> F{"Errors present?"}
  F -- yes --> G{"Skip invalid ticked?"}
  G -- no --> G1["Commit disabled"]
  G -- yes --> H["POST /employees/import/{importId}/commit skipInvalid=true"]
  F -- no --> H
  H --> I{"importId valid and file unchanged?"}
  I -- no --> I1["409 EMP_IMPORT_EXPIRED"]
  I -- yes --> J["One transaction: create employees with temporary passwords, audit EMPLOYEES_IMPORTED"]
  J --> K["Result summary and error report"]
```

**5. Business rules and validations**
1. File: `.csv`, UTF-8 (BOM tolerated), <= 1 MB, <= 1000 data rows, header row required with columns `firstName,lastName,email,roleCodes,joiningDate,designation,teamName,managerEmail,phone,office` (extra columns -> warning, missing required ones -> `EMP_IMPORT_FILE_INVALID`). Required: `firstName,lastName,email,roleCodes,joiningDate`.
2. Each row uses the exact EMP-02 validation rules; errors carry the row number (1-based, excluding header) and stable code.
3. Duplicates inside the file (same email, case-insensitive) mark the later rows `EMP_IMPORT_DUPLICATE_IN_FILE`.
4. `roleCodes` are `;`-separated codes of existing roles (never display names), as shown on the Roles screen. `teamName` and `managerEmail` are resolved by exact case-insensitive match; unresolved -> Warning (row imports without it) for teamName, Error for managerEmail (`EMP_MANAGER_INVALID`). A manager may be created earlier in the same file (resolved in a second pass).
5. Dry run performs no writes and sends nothing. It returns an `importId` bound to the file hash; commit takes only the `importId` (not a new file), valid for 30 minutes, usable once.
6. Commit re-validates (data may have changed) and is all-or-nothing for the valid rows in a single transaction; with `skipInvalid=false` any error blocks the commit (`EMP_IMPORT_HAS_ERRORS`).
7. Cells that start with `=`, `+`, `-`, `@` are stored as-is but the error-report CSV prefixes them with `'` (CSV/formula injection protection on export).
8. Each created employee gets a generated temporary password (EMP-02 rule 7). After commit the creator downloads a **credentials file** (CSV: email, temporary password) once; it is generated in memory, sent with `Cache-Control: no-store`, never stored, and not retrievable again (use Reset password). Nothing is emailed.
9. Rate limit: 5 imports/hour/user. Audit `EMPLOYEES_IMPORTED` with counts and file hash (not the file contents).
10. Max one active import per user; starting another replaces the first (idempotent re-upload).

**6. UI states.** Uploading progress, validating spinner, empty file error, results table paging at 100 rows, expired import banner, success summary with one-time "Download credentials" button and a link to `/employees?passwordChangePending=true`.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/employees/import?dryRun=true | `employees.manage` | multipart CSV | 200 `{ importId, expiresAtUtc, summary{valid,errors,warnings}, rows[] }` | EMP_IMPORT_FILE_INVALID, RATE_LIMITED |
| POST | /api/v1/employees/import/{importId}/commit | `employees.manage` | `{ skipInvalid }` | 200 `{ created, skipped, errorReportUrl }` | EMP_IMPORT_EXPIRED, EMP_IMPORT_HAS_ERRORS |
| GET | /api/v1/employees/import/template | `employees.manage` | none | CSV file | PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S94 | Given a valid 3-row CSV, when dry-running, then summary valid=3 and no employees or outbox rows exist | Integration |
| EMP-S95 | Given a file of 1 MB + 1 byte, 1001 rows, a non-UTF-8 file, or missing a required header, when uploading, then EMP_IMPORT_FILE_INVALID (1000 rows and 1 MB exactly pass) | Unit |
| EMP-S96 | Given rows with a bad email, an existing email, and an in-file duplicate, when dry-running, then each error has the right row number and code | Unit |
| EMP-S97 | Given a dry-run with errors, when committing with skipInvalid=false, then EMP_IMPORT_HAS_ERRORS and nothing is created | Integration |
| EMP-S98 | Given skipInvalid=true, when committing, then only valid rows are created in one transaction and counts match | Integration |
| EMP-S99 | Given a commit after 31 minutes or a second commit of the same importId, when called, then EMP_IMPORT_EXPIRED | Integration |
| EMP-S100 | Given another admin created a conflicting email between preview and commit, when committing, then that row is rejected at commit and others proceed (skipInvalid) | Integration |
| EMP-S101 | Given an unknown role code, when validating, then the row errors EMP_ROLE_INVALID | Unit |
| EMP-S102 | Given managerEmail refers to a row earlier or later in the same file, when validating, then it resolves | Unit |
| EMP-S103 | Given a cell "=cmd|..." in the error report, when exported, then it is prefixed with a single quote | Unit |
| EMP-S104 | Given 100 created employees, when the import commits, then the credentials CSV downloads once with 100 distinct temporary passwords, and a second request for it returns 404 | Integration |
| EMP-S105 | Given a caller without employees.manage, when uploading, then 403 | Integration |
| EMP-S106 | Given the 6th import within an hour, when uploading, then RATE_LIMITED | Integration |
| EMP-S107 | Given the review step, when errors exist and skip is unticked, then the Import button is disabled; ticking enables it with the corrected count | Component |
| EMP-S108 | Given an import completes, when the audit is read, then EMPLOYEES_IMPORTED holds counts and file hash but no row content | Integration |
| EMP-S109 | Given the full wizard, when uploading, reviewing, committing, then the success page lists created count and the credentials file downloads and the employees show "Password change pending" | E2E |

---

## EMP-08 Roles and permissions management (role editor)

**1. Purpose.** Let an administrator create, edit, clone and delete roles from a screen and choose exactly which permissions each role carries. Roles are **data that the business owns**: the product ships the list of *permissions* (fixed in code because endpoints check them), one protected role, and editable starter roles (Developer, Manager, Admin/HR and Reviewer).

**2. Actors and permissions.** `roles.manage` (scope all) for the Roles screens and every write. Listing roles for pickers (EMP-01 filter, EMP-02, EMP-04) needs `employees.manage` or `roles.manage`. Read-only role detail for `employees.view` holders is not offered in this phase.

**3. Wireframes** (routes `/admin/roles`, `/admin/roles/new`, `/admin/roles/{id}`)

```text
Roles list                                                       [PageHeader] [New role]
+--------------------------------------------------------------------------------------+
| [FilterBar] Search roles...                                      [+ New role v]       |
|                                          (New role | Create from template | Clone)    |
| [DataTable]                                                                           |
| Name                  Description              Permissions  Employees  Type   Actions |
| System Administrator  Full access (protected)  38           1          System  View    |
| Developer             Logs time, raises ...    14           25         Custom  Edit v  |
| Manager               Team and project ...     21           6          Custom  Edit v  |
| Reviewer              Read-only reports        9            2          Custom  Edit v  |
|  [StatusBadge System] cannot be edited or deleted.   Edit v = Edit | Clone | Delete   |
+--------------------------------------------------------------------------------------+

Role editor (create and edit)
+--------------------------------------------------------------------------------------+
| [PageHeader] Edit role: Manager                          [Cancel] [Save changes]      |
| Name *        [ Manager                 ]  (3-50 chars, unique)                       |
| Description   [ Leads a team and its projects                              ]  0/250   |
| [InlineAlert info] Saving affects 6 employees. Their access updates within a minute.  |
|                                                                                      |
| Permissions   [Search permissions...]   [Select all in module] [Clear all]            |
| 14 of 38 selected                                                                    |
| v Employees and teams                                                                |
|    [x] employees.view          View employee directory           scope: team         |
|    [ ] employees.manage        Create and edit employees         scope: all          |
|    [ ] teams.manage            Manage teams                      scope: all          |
| v Projects and tasks                                                                  |
|    [x] projects.view           ...                               scope: member       |
|    [x] projects.manage         ...  requires projects.view       scope: own          |
|    [x] tasks.manage            ...  requires tasks.view          scope: project      |
| v Time and leave   v Blockers   v Timesheets   v Reports   v Administration           |
| [Alert] You cannot grant permissions you do not hold yourself (locked boxes).         |
| Right panel: [Employees with this role (6)]  Priya N, Ravi R, ... [View all]          |
+--------------------------------------------------------------------------------------+

Delete role dialog
+----------------------------------------------+
| [ConfirmDialog] Delete role "Reviewer"?       |
| 2 employees still have this role. Remove the  |
| role from them first.            [Close]      |
+----------------------------------------------+
```

Shared components: `[DataTable]`, `[FilterBar]`, `[FormField]`, `[PermissionGate]`, `[ConfirmDialog]`, `[StatusBadge]`, `[InlineAlert]`, `[EmptyState]`, and a new feature widget `PermissionMatrix` (grouped checkboxes with dependency awareness).

**4. Flow**

```mermaid
flowchart TD
  A["Admin opens Roles"] --> B{"New, template, clone or edit?"}
  B --> C["Editor opens, pre-filled when from a template or clone"]
  C --> D["Admin ticks permissions; required permissions are ticked automatically"]
  D --> E["Save: POST or PUT /roles with If-Match"]
  E --> F{"Name unique, 1+ permission, all codes valid?"}
  F -- no --> F1["400 field errors"]
  F -- yes --> G{"Dependencies satisfied?"}
  G -- no --> G1["422 ROLE_PERMISSION_DEPENDENCY_MISSING"]
  G -- yes --> H{"Granting only permissions the caller holds?"}
  H -- no --> H1["403 ROLE_CANNOT_GRANT_UNHELD"]
  H -- yes --> I{"Edit would leave no active role manager?"}
  I -- yes --> I1["409 ROLE_LAST_ROLE_MANAGER"]
  I -- no --> J["Save, bump permission version for every holder, audit diff"]
  J --> K["Holders: AUTH_TOKEN_STALE, refresh, new permissions"]
```

**5. Business rules and validations**
1. **Seeding.** At first start-up the system creates the protected **System Administrator** role (`isSystem = true`) and the starter roles Developer, Manager, Admin/HR and Reviewer, taken from the permission matrix in `03-feature-catalog-and-permission-matrix.md`. Each starter role is created once, found again by its code (including after deletion), so renames, permission changes and deletions survive restarts. All other roles are created in the application.
2. `name`: required, trimmed, 3 to 50 characters, unique case-insensitively among non-deleted roles (`ROLE_NAME_DUPLICATE`). `description`: optional, up to 250 characters. A `code` (immutable slug, for example `manager`) is generated from the name at creation, for imports and audit; renaming a role never changes its code.
3. A role has at least 1 permission (`ROLE_PERMISSIONS_REQUIRED`). Every permission code must exist in the code-defined permission catalog (`ROLE_PERMISSION_INVALID`); duplicates in the request are ignored.
4. **Dependencies** are defined once in code (`PermissionDependencies`): for example `projects.manage` requires `projects.view`, `tasks.manage` requires `tasks.view`, `employees.manage` requires `employees.view`, `reports.view.all` requires `reports.view.team`. The editor ticks required permissions automatically and prevents unticking a permission that another ticked one needs; the API rejects a violating set with `ROLE_PERMISSION_DEPENDENCY_MISSING` and lists the missing codes.
5. **Data scope is a property of the permission, not the role** (for example `reports.view.team` is always team-scoped). The editor shows the scope as read-only text so that admins know what they are granting.
6. **No privilege escalation:** a caller can only add permissions they hold themselves (`ROLE_CANNOT_GRANT_UNHELD`); permissions they do not hold appear as locked checkboxes. Holders of the System Administrator role hold everything, so are not limited.
7. **Lock-out protection:** a change or delete must leave at least one ACTIVE employee holding `roles.manage`, and the existing EMP-04 rule (last holder of `employees.manage`) still applies. Violation returns `ROLE_LAST_ROLE_MANAGER`. The check runs in the same serialisable transaction as the write.
8. **Delete:** allowed only for custom roles with no employees assigned (`ROLE_IN_USE`, response includes the count). Delete is a soft delete (audit and history keep the name); the name becomes reusable. Roles that were deleted never appear in pickers.
9. **System Administrator:** always holds **every** permission, including permissions added by later releases (a start-up synchroniser adds new codes to it and logs the change). It cannot be edited, renamed or deleted (`ROLE_SYSTEM_PROTECTED`); it can be cloned. It cannot be the only protection against lock-out: at least one active employee must hold it or another role with `roles.manage`.
10. **Templates are suggestions, not rows:** "Create from template" offers recommended starting bundles (Developer, Manager, Admin/HR, Reviewer, taken from the permission matrix in `03-feature-catalog-and-permission-matrix.md`) as a pre-filled editor. Nothing is stored until the admin presses Save; the admin may change anything first. Templates live in code as a constant and are read through `GET /role-templates`.
11. **Clone** copies the permissions and asks for a new name (`Copy of ...` suggested).
12. **Saving a role changes access for everyone who holds it:** the permission version is bumped for each holder in one batch, caches are invalidated, and the editor shows "Saving affects N employees" before saving. The effect is visible on each holder's next request after the cache window (60 s) through `AUTH_TOKEN_STALE` and refresh.
13. Concurrent edits: `If-Match` on `PUT` and `DELETE` (stale gives `CONCURRENCY_CONFLICT`, 409, with the current version).
14. Up to 50 roles in total (`ROLE_LIMIT_REACHED`), protecting the editor and the UI from runaway data.
15. Audit `ROLE_CREATED`, `ROLE_UPDATED` (with the added and removed permission codes), `ROLE_DELETED`, `ROLE_CLONED`. Code never compares role names or codes for access decisions (permission checks only).
16. The Roles menu item and routes need `roles.manage`; the API is the authority.

**6. UI states.** Loading skeleton for the table and for the matrix; empty list shows only the System Administrator row plus "Create your first role" guidance; save disabled until the form is valid and changed; unsaved-changes prompt on navigation; conflict banner with "Reload"; forbidden redirects to the 403 page; locked checkboxes carry a tooltip "You do not hold this permission".

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/permissions | `roles.manage` | none | grouped catalog `{ module, permissions[{ code, description, scope, requires[] }] }` | PERMISSION_DENIED |
| GET | /api/v1/role-templates | `roles.manage` | none | `[{ key, name, description, permissionCodes[] }]` | PERMISSION_DENIED |
| GET | /api/v1/roles | `employees.manage` or `roles.manage` | `search`, paging | list `{ id, code, name, description, permissionCount, employeeCount, isSystem }` | PERMISSION_DENIED |
| GET | /api/v1/roles/{id} | `roles.manage` | none | role with `permissionCodes[]`, ETag | ROLE_NOT_FOUND |
| GET | /api/v1/roles/{id}/employees | `roles.manage` | paging | employees holding the role | ROLE_NOT_FOUND |
| POST | /api/v1/roles | `roles.manage` | `{ name, description, permissionCodes[] }`, `Idempotency-Key` | 201 role | VALIDATION_FAILED, ROLE_NAME_DUPLICATE, ROLE_PERMISSIONS_REQUIRED, ROLE_PERMISSION_INVALID, ROLE_PERMISSION_DEPENDENCY_MISSING, ROLE_CANNOT_GRANT_UNHELD, ROLE_LIMIT_REACHED |
| POST | /api/v1/roles/{id}/clone | `roles.manage` | `{ name }` | 201 role | ROLE_NOT_FOUND, ROLE_NAME_DUPLICATE, ROLE_LIMIT_REACHED |
| PUT | /api/v1/roles/{id} | `roles.manage` | `{ name, description, permissionCodes[] }`, `If-Match` | 200 role plus `affectedEmployees` | as POST plus ROLE_SYSTEM_PROTECTED, ROLE_LAST_ROLE_MANAGER, CONCURRENCY_CONFLICT |
| DELETE | /api/v1/roles/{id} | `roles.manage` | `If-Match` | 204 | ROLE_SYSTEM_PROTECTED, ROLE_IN_USE, ROLE_LAST_ROLE_MANAGER, CONCURRENCY_CONFLICT |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S110 | Given a fresh install, when the system starts, then System Administrator holds every permission and the editable roles Developer, Manager, Admin/HR and Reviewer exist | Integration |
| EMP-S157 | Given a starter role was renamed, changed or deleted, when the system starts again, then it stays that way | Integration |
| EMP-S111 | Given an admin with roles.manage, when creating "Team Lead" with valid permissions, then 201, the code is `team-lead`, and the audit ROLE_CREATED lists the permissions | Integration |
| EMP-S112 | Given a name that differs only by case or surrounding spaces from an existing role, when creating, then 400 ROLE_NAME_DUPLICATE | Unit |
| EMP-S113 | Given names of 2 and 51 characters, when saving, then VALIDATION_FAILED; 3 and 50 characters pass | Unit |
| EMP-S114 | Given an empty permission list, when saving, then ROLE_PERMISSIONS_REQUIRED | Unit |
| EMP-S115 | Given an unknown permission code, when saving, then ROLE_PERMISSION_INVALID naming the code | Unit |
| EMP-S116 | Given projects.manage without projects.view, when saving, then 422 ROLE_PERMISSION_DEPENDENCY_MISSING listing projects.view | Unit |
| EMP-S117 | Given the editor, when ticking tasks.manage, then tasks.view is ticked automatically; when trying to untick tasks.view while tasks.manage is ticked, then it is blocked with an explanation | Component |
| EMP-S118 | Given a caller who does not hold reports.view.all, when adding it to a role, then 403 ROLE_CANNOT_GRANT_UNHELD and the UI does not offer it | Integration |
| EMP-S119 | Given a System Administrator holder, when granting any permission, then it is allowed | Integration |
| EMP-S120 | Given the System Administrator role, when updating, renaming or deleting it, then ROLE_SYSTEM_PROTECTED, and the editor opens read-only | Integration |
| EMP-S121 | Given a release adds a new permission code, when the app starts, then System Administrator gains it, custom roles do not, and the change is logged | Integration |
| EMP-S122 | Given a role held by 6 employees, when its permissions change, then all 6 permission versions are bumped in one transaction and their next request yields AUTH_TOKEN_STALE then new permissions | Integration |
| EMP-S123 | Given a role edit that removes a permission, when a holder refreshes, then the endpoint guarded by that permission returns 403 and the menu item disappears | E2E |
| EMP-S124 | Given a failure midway through bumping permission versions, when saving, then nothing is changed (single transaction) | Integration |
| EMP-S125 | Given a role with 2 employees, when deleting, then 409 ROLE_IN_USE with count 2 and the role remains | Integration |
| EMP-S126 | Given an unused custom role, when deleting, then 204, it disappears from pickers, the audit is written, and its name can be reused | Integration |
| EMP-S127 | Given the only active holder of roles.manage edits their own role to drop roles.manage, when saving, then 409 ROLE_LAST_ROLE_MANAGER | Unit |
| EMP-S128 | Given two admins who are the only holders of roles.manage, when each concurrently removes it from the other's role, then exactly one succeeds | Integration |
| EMP-S129 | Given a deactivated employee is the only other holder of roles.manage, when the last active holder removes it, then ROLE_LAST_ROLE_MANAGER (inactive holders do not count) | Unit |
| EMP-S130 | Given a stale ETag, when saving or deleting, then CONCURRENCY_CONFLICT with the current version and no partial change | Integration |
| EMP-S131 | Given the "Create from template: Manager" action, when the editor opens, then fields are pre-filled and no role exists until Save | Component |
| EMP-S132 | Given a template whose permission is not held by the caller, when opened, then that box is locked and Save is blocked until it is cleared (ROLE_CANNOT_GRANT_UNHELD) | Component |
| EMP-S133 | Given a clone request without a new name or with a duplicate name, then VALIDATION_FAILED or ROLE_NAME_DUPLICATE; with a valid name the permissions are copied and employees are not | Integration |
| EMP-S134 | Given 50 roles exist, when creating or cloning another, then ROLE_LIMIT_REACHED | Unit |
| EMP-S135 | Given a caller without roles.manage, when calling any role write or GET /permissions, then 403; GET /roles works with employees.manage | Integration |
| EMP-S136 | Given a role renamed from "Manager" to "Team Manager", when checking access for its holders, then nothing changes (checks use permissions, never names) and the code stays `manager` | Unit |
| EMP-S137 | Given unsaved edits, when navigating away, then a confirm prompt appears; Cancel keeps the edits | Component |
| EMP-S138 | Given the editor with 6 holders, when about to save, then the banner "Saving affects 6 employees" is shown; with 0 holders it is not | Component |
| EMP-S139 | Given the CSV importer (EMP-07), when a row names a role code of a custom role, then it resolves, and a deleted role code gives EMP_ROLE_INVALID | Unit |
| EMP-S140 | Given the full journey, when an admin creates a role, assigns it to a new employee, and that employee signs in, then only the role's menu items appear | E2E |

---

## Addendum: reporting-line history and hierarchy scope (decision B4)

**Data.** `EmployeeManagerAssignment`: `id, employeeId, managerId, effectiveFrom, effectiveTo (null = current)`. At most one open row per employee; rows never overlap; no row is deleted. `Employee.managerId` is a denormalised view of the open row.

**Hierarchy.** A manager's scope is the whole tree below them (direct and indirect reports) plus members of teams they lead. Cycles are rejected (`EMP_MANAGER_CYCLE`).

**Visibility rules** (used by reports, timesheets, leave, blockers, dashboards through `ITeamScopeProvider`):
1. A **current manager** sees a current report's data for all dates, past and present.
2. A **former manager** sees that person's data only for dates inside the window they managed them (`effectiveFrom <= date < effectiveTo`).
3. A manager above in the chain sees the person only while the intermediate chain still connects them, with the same windows.
4. The person always sees their own data. Offices (CFG-04 addendum) intersect with these rules for office-scoped roles.
5. Approvals (leave, timesheet) go to the **current** manager at the time of the request; a pending request follows the employee to the new manager on transfer.

| ID | Given / When / Then | Layer |
|---|---|---|
| EMP-S141 | Given A manages B and B manages C, when A opens reports, then C's data is included (indirect report) | Integration |
| EMP-S142 | Given C moved from manager M1 to M2 on 1 Mar, when M2 views C, then all of C's data (before and after 1 Mar) is visible | Integration |
| EMP-S143 | Given the same transfer, when M1 views C, then only data dated before 1 Mar is visible and nothing from 1 Mar on | Integration |
| EMP-S144 | Given a manager change effective in the past, then the old row closes at that date and the new one opens, with no gap or overlap | Unit |
| EMP-S145 | Given a manager change that would create a cycle, then EMP_MANAGER_CYCLE | Unit |
| EMP-S146 | Given a backdated change beyond `employees.managerBackdateDays`, then 422 | Unit |
| EMP-S147 | Given a pending leave request when the employee transfers, then it appears in the new manager's queue and not the old one's | Integration |
| EMP-S148 | Given a former manager, when requesting a report for a range partly outside their window, then rows outside the window are excluded and totals are flagged partial | Integration |
| EMP-S149 | Given the manager row history, when listing it on the employee page, then all windows show newest first and an audit entry exists per change | Component |
| EMP-S150 | Given a person with no manager, then LEAVE_NO_APPROVER and TIMESHEET_NO_APPROVER still apply | Unit |
