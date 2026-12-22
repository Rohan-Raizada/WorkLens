# PRJ: Projects

Features: PRJ-01 .. PRJ-05. Cross-module conventions (error envelope, 404-vs-403 scope rule, ETag concurrency, paging, audit, team scope) are in `authentication-and-session.md` section 0. Scenario IDs `PRJ-Snn` are numbered across this file.

## Data and shared rules

| Field | Rule |
|---|---|
| `id`, `code` | `code` 2-10 chars `[A-Z0-9]`, unique, immutable after create (used as the task key prefix, e.g. `BILL-142`) |
| `name` | 3-100 chars, trimmed, unique among non-archived, non-deleted projects (case-insensitive) |
| `description` | 0-2000 chars, plain text |
| `type` | `BILLABLE` or `INTERNAL` (enum `ProjectType`) |
| `status` | `PLANNED`, `ACTIVE`, `ON_HOLD`, `COMPLETED`, `ARCHIVED` (enum `ProjectStatus`) |
| `ownerId` | ACTIVE employee holding `projects.manage` |
| `startDate`, `endDate` | `DateOnly`; `endDate` optional and >= `startDate` |
| `estimatedHours` | optional decimal 0.5-100000, step 0.5 |
| `statusBeforeArchive` | stored so unarchive restores it |
| `rowVersion` | optimistic concurrency |

**Project work policy** (single `IProjectWorkPolicy`, used by TSK and LOG so rules cannot drift):

| Status | New tasks | Task transitions | New work logs | Edit project fields |
|---|---|---|---|---|
| PLANNED | yes | yes | yes | yes |
| ACTIVE | yes | yes | yes | yes |
| ON_HOLD | no (`PRJ_NOT_ACCEPTING_WORK`) | only to CANCELLED | yes (in-flight work) | yes |
| COMPLETED | no | none | no (`PRJ_NOT_ACCEPTING_WORK`) | description only |
| ARCHIVED | no | none | no | none (`PRJ_READ_ONLY`) |

Roles are never named in rules; scopes: `projects.view` = projects where the caller is a member (developer), member or one of whose members is in the caller's team (manager), or all (admin, reviewer). `projects.manage` and `projects.members.manage` = projects the caller owns (manager) or all (admin).

---

## PRJ-01 Project list with filters (status, type, mine)

**1. Purpose.** Show the projects the user may see, with health at a glance, and a quick route to detail.

**2. Actors and permissions.** `projects.view` (scope as above). Create button gated by `projects.manage`.

**3. Wireframe** (route `/projects`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Projects                          [PermissionGate projects.manage]      |
|                                                [ + New project ]                     |
| [FilterBar] Search [ name or code ]  Status [Active, Planned v]  Type [All v]        |
|             [x] Mine (owner or member)  [ ] Show archived          [Clear]           |
+--------------------------------------------------------------------------------------+
| [DataTable]                                                                          |
| Code | Name (sort)      | Type   | Status | Owner   | Mem | Progress | Hours act/est  |
| BILL | Billing Revamp   | Intern | (A)    | R. Rao  | 6   | [====- ] 62% | 310 / 420   |
| CRM  | CRM Migration    | Billab | (H)    | M. Chen | 4   | [==---] 35% | 120 / 100 !  |
| INFRA| Infra Hardening  | Intern | (P)    | R. Rao  | 2   | [-----]  0% |   0 / -      |
|  (A)(H)(P)=[StatusBadge]; "!" = overrun flag (>120% of estimate)                     |
+--------------------------------------------------------------------------------------+
| [< Prev] 1 2 3 [Next >]    Rows per page [25 v]                                      |
Empty: [EmptyState] "No projects yet" (+ [ New project ] if projects.manage)
       or "No projects match your filters" [Clear filters]
Error: [ErrorState] [Retry]            Loading: [Skeleton] rows
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /projects"] --> B["Read filters from URL, GET /projects"]
  B --> C{"Result"}
  C -- "403" --> C1["403 page"]
  C -- "400" --> C2["Reset invalid filter, toast"]
  C -- "5xx" --> C3["ErrorState, retry"]
  C -- "200 empty" --> D{"Any filter active?"}
  D -- yes --> D1["No match EmptyState"]
  D -- no --> D2["No projects EmptyState"]
  C -- "200 items" --> E["Render rows"]
  E --> F["Click row"] --> G["/projects/{id}"]
```

**5. Business rules and validations**
1. Default filter: `status=PLANNED,ACTIVE,ON_HOLD,COMPLETED` (ARCHIVED hidden unless `Show archived` / explicit status).
2. `mine=true` limits to projects where the caller is the owner or a current member; it narrows, never widens, the visibility scope.
3. Filters: `status[]` (enum), `type` (enum), `ownerId`, `q` (2-100 chars, matches name or code, case-insensitive). Unknown values -> `VALIDATION_FAILED`.
4. Sort whitelist: `name`, `code`, `status`, `type`, `owner`, `startDate`, `endDate`, `progress`, `updatedAt`. Default `name:asc`.
5. Progress and hours come from the same calculation as PRJ-05 (single `IProjectMetricsQuery`), so list and overview never disagree. A project with no estimate shows `-` and no overrun flag.
6. Overrun flag when `actualHours > 1.2 * estimatedHours` (strictly greater) and `estimatedHours > 0`.
7. Hours shown to a developer are the project aggregate; per-person hours are not exposed (see PRJ-05 rule 6).
8. Out-of-scope projects never appear and `totalCount` excludes them.
9. Paging per conventions.

**6. UI states.** Loading, empty (two variants), error, forbidden, stale (refetch on window focus after 2 minutes).

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/projects | `projects.view` | `q, status[], type, ownerId, mine, sort, page, pageSize` | paged `{ id, code, name, type, status, owner, memberCount, progressPct, actualHours, estimatedHours, overrun }` | VALIDATION_FAILED, PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| PRJ-S01 | Given a developer who is a member of 2 of 5 projects, when listing, then only those 2 return | Integration |
| PRJ-S02 | Given a manager who is a member of A and whose team member is on B, when listing, then A and B return and C does not | Integration |
| PRJ-S03 | Given an admin or reviewer, when listing, then all non-archived projects return | Integration |
| PRJ-S04 | Given no status filter, when listing, then ARCHIVED projects are excluded; with status=ARCHIVED they appear | Integration |
| PRJ-S05 | Given mine=true for an admin, when listing, then only projects they own or belong to | Integration |
| PRJ-S06 | Given q of 1 char or 101 chars, when listing, then VALIDATION_FAILED; 2 and 100 pass | Unit |
| PRJ-S07 | Given actual = 120.0% and 120.1% of estimate, when computing the flag, then false and true respectively | Unit |
| PRJ-S08 | Given estimate null or 0, when computing, then progress by task count and no overrun flag | Unit |
| PRJ-S09 | Given a caller without projects.view, when listing, then 403 | Integration |
| PRJ-S10 | Given sort=budget, when listing, then VALIDATION_FAILED | Integration |
| PRJ-S11 | Given a non-manager, when the page renders, then New project is absent | Component |
| PRJ-S12 | Given no projects at all vs filters excluding all, when rendered, then the two distinct EmptyStates appear | Component |
| PRJ-S13 | Given list and overview for the same project, when compared, then progress and hours are equal | Integration |
| PRJ-S14 | Given filter state, when reloading the page, then URL restores filters | Component |

---

## PRJ-02 Create and edit project

**1. Purpose.** Register a project with its basic data and keep it up to date.

**2. Actors and permissions.** `projects.manage`. A manager can create projects (becoming owner) and edit projects they own; an admin can create and edit any and may set any eligible owner.

**3. Wireframe** (routes `/projects/new`, `/projects/{id}/edit`, shared `[ProjectForm]`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] New project                                                             |
| [FormField] Name *        [ Billing Revamp ____________ ] (3-100)                    |
| [FormField] Code *        [ BILL ] (2-10, A-Z 0-9, cannot change later)              |
| [FormField] Type *        (o) Internal  ( ) Billable                                  |
| [FormField] Description   [ textarea ........................ ] 0/2000                |
| [FormField] Start date *  [ 2026-01-05 ]   [FormField] End date [ 2026-06-30 ]       |
| [FormField] Estimate (h)  [ 420 ]                                                    |
| [FormField] Owner *       [ Ravi Rao v ]  (admin: any eligible; manager: fixed self) |
|                                         [Cancel]  [Create project]                   |
+--------------------------------------------------------------------------------------+
Edit mode: code read-only; type read-only once any work log exists (hint shown);
           [ConflictBanner] on stale; ARCHIVED/COMPLETED -> read-only banner.
Errors inline: "A project with this name already exists." "End date is before start date."
```

**4. Flow**

```mermaid
flowchart TD
  A["Open form"] --> B["Fill fields"]
  B --> C{"Client validation?"}
  C -- no --> C1["Inline errors"]
  C -- yes --> D["POST or PUT (If-Match on edit)"]
  D --> E{"Server checks"}
  E -- "name or code taken" --> E1["409 PRJ_NAME_DUPLICATE / PRJ_CODE_DUPLICATE"]
  E -- "owner not allowed" --> E2["400 PRJ_OWNER_NOT_ALLOWED"]
  E -- "read-only status" --> E3["409 PRJ_READ_ONLY"]
  E -- "type locked" --> E4["409 PRJ_TYPE_LOCKED"]
  E -- stale --> E5["409 CONCURRENCY_CONFLICT"]
  E -- ok --> F["Persist, owner added as OWNER member, audit"]
  F --> G["Go to /projects/{id}"]
```

**5. Business rules and validations**
1. `name` required 3-100, trimmed, unique among non-archived non-deleted projects (`PRJ_NAME_DUPLICATE`). Archived names may be reused.
2. `code` required on create, 2-10 chars `[A-Z0-9]`, globally unique including archived (`PRJ_CODE_DUPLICATE`); immutable afterwards (changing it -> `VALIDATION_FAILED`).
3. `type` required: `BILLABLE`|`INTERNAL`. After the first work log exists on any task of the project, type cannot change (`PRJ_TYPE_LOCKED`) because it would reclassify history.
4. `startDate` required. `endDate` optional, >= `startDate` (`PRJ_DATES_INVALID`). Dates before 2000-01-01 or after 2100-12-31 rejected.
5. `estimatedHours` optional, 0.5-100000 in 0.5 steps; may be edited at any time (audited with old/new).
6. Owner: must be ACTIVE and hold `projects.manage`. A caller whose scope is "own" (manager) may only set `ownerId = self` on create (`PRJ_OWNER_NOT_ALLOWED` otherwise); ownership transfer is PRJ-03.
7. On create the status is `PLANNED`, the owner becomes a member with member role `OWNER`.
8. Editing is subject to the work policy table: ARCHIVED -> `PRJ_READ_ONLY`; COMPLETED -> only `description` editable.
9. Reducing `endDate` below the latest due date of open tasks does not block but returns `warnings: [{ code: "PRJ_END_BEFORE_TASK_DUE", count }]`.
10. Edit requires `If-Match` (428/409 per conventions). A manager editing a project they do not own gets 404 if not visible, 403 if visible but without ownership (`PERMISSION_DENIED`).
11. Audit `PROJECT_CREATED`, `PROJECT_UPDATED` with changed fields only.
12. `Idempotency-Key` supported on create.

**6. UI states.** Loading lookups (owner picker); submit disabled during save; dirty guard; read-only banner for COMPLETED/ARCHIVED; conflict banner; forbidden 403 page; owner field disabled (fixed to self) for managers.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/projects | `projects.manage` | `{ name, code, type, description?, startDate, endDate?, estimatedHours?, ownerId? }` | 201 project | VALIDATION_FAILED, PRJ_NAME_DUPLICATE, PRJ_CODE_DUPLICATE, PRJ_DATES_INVALID, PRJ_OWNER_NOT_ALLOWED |
| GET | /api/v1/projects/{id} | `projects.view` | none | 200 project + ETag | RESOURCE_NOT_FOUND |
| PUT | /api/v1/projects/{id} | `projects.manage` | editable fields, `If-Match` | 200 project + `warnings[]` | PRJ_NAME_DUPLICATE, PRJ_TYPE_LOCKED, PRJ_READ_ONLY, PRJ_DATES_INVALID, CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED, PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| PRJ-S15 | Given valid input from a manager, when creating, then 201, status PLANNED, owner = manager and is an OWNER member, audit PROJECT_CREATED | Integration |
| PRJ-S16 | Given name "billing revamp" vs existing "Billing Revamp" (non-archived), when creating, then PRJ_NAME_DUPLICATE; if the existing is archived it succeeds | Integration |
| PRJ-S17 | Given an existing code (even archived), when creating, then PRJ_CODE_DUPLICATE | Integration |
| PRJ-S18 | Given code values "A", "AB", "ABCDEFGHIJ", "ABCDEFGHIJK", "ab-1", when creating, then only the 2 and 10 char uppercase alphanumerics pass | Unit |
| PRJ-S19 | Given name length 2, 3, 100, 101, when creating, then only 3 and 100 pass | Unit |
| PRJ-S20 | Given endDate = startDate and endDate = startDate - 1 day, when saving, then accepted and PRJ_DATES_INVALID | Unit |
| PRJ-S21 | Given estimatedHours 0, 0.5, 100000, 100000.5, 1.3, when saving, then only 0.5 and 100000 pass | Unit |
| PRJ-S22 | Given a manager sets ownerId to another manager, when creating, then PRJ_OWNER_NOT_ALLOWED; an admin doing so succeeds | Integration |
| PRJ-S23 | Given an owner candidate lacking projects.manage or inactive, when assigning, then rejected | Unit |
| PRJ-S24 | Given a manager who is a member but not owner, when editing, then 403 PERMISSION_DENIED; for an invisible project 404 | Integration |
| PRJ-S25 | Given work logs exist, when changing type, then PRJ_TYPE_LOCKED; with no logs it succeeds | Integration |
| PRJ-S26 | Given an attempt to change code, when editing, then VALIDATION_FAILED | Unit |
| PRJ-S27 | Given a COMPLETED project, when editing name, then PRJ_READ_ONLY; editing description succeeds | Unit |
| PRJ-S28 | Given endDate set before an open task's due date, when saving, then success plus warning PRJ_END_BEFORE_TASK_DUE | Integration |
| PRJ-S29 | Given two editors, when the second saves with a stale ETag, then CONCURRENCY_CONFLICT | Integration |
| PRJ-S30 | Given a manager on the form, when rendered, then the owner field is fixed to self and disabled | Component |
| PRJ-S31 | Given a double click on Create, when pressed twice, then only one project is created | Component |

---

## PRJ-03 Manage project members

**1. Purpose.** Control who works on a project: add, remove, and transfer ownership, while keeping history intact.

**2. Actors and permissions.** `projects.members.manage` (manager: projects they own; admin: all). Viewing members needs `projects.view`.

**3. Wireframe** (tab "Members" on `/projects/{id}`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Billing Revamp > Members (6)       [PermissionGate projects.members.manage]
|                                                 [ + Add members ] [ Transfer owner ] |
| [DataTable] Name (sort)  | Designation | Team  | Project role | Since      | Open tasks|
|             Ravi Rao     | Eng Manager | Core  | OWNER        | 2026-01-05 | 0         |
|  Asha Verma  | Sr Engineer | Core  | MEMBER  | 2026-01-12 | 3  [Remove]|
|  Dev Patel  | Engineer  | QA  | MEMBER  | 2026-02-02 | 0  [Remove]|
|  Former members (toggle):  Mia Chen  left 2026-03-01                                 |
+--------------------------------------------------------------------------------------+
Add members dialog [ConfirmDialog-style form]:
| Search active employees [ ........ v ]  (already members are disabled)               |
| Selected: Asha V, Dev P                                  [Cancel] [Add 2 members]     |
Remove dialog: | Remove Dev Patel? Their past logs stay. [Cancel] [Remove]              |
Blocked: [Alert] "Asha has 3 open tasks. Reassign them first." [View tasks]           |
```

**4. Flow**

```mermaid
flowchart TD
  A["Add members"] --> B["POST /projects/{id}/members employeeIds"]
  B --> C{"Project status allows?"}
  C -- "ARCHIVED" --> C1["409 PRJ_READ_ONLY"]
  C -- ok --> D{"All active employees, total <= 200?"}
  D -- no --> D1["400 PRJ_MEMBER_INVALID / PRJ_MEMBER_LIMIT"]
  D -- yes --> E["Add or re-activate membership, notify members, audit"]
  F["Remove member"] --> G{"Is owner?"}
  G -- yes --> G1["409 PRJ_OWNER_REMOVAL"]
  G -- no --> H{"Open assigned tasks?"}
  H -- yes --> H1["409 PRJ_MEMBER_HAS_OPEN_TASKS with count"]
  H -- no --> I["Set LeftOn = today, keep history, audit"]
  J["Transfer owner"] --> K{"New owner is member, active, has projects.manage?"}
  K -- no --> K1["400 PRJ_OWNER_NOT_ALLOWED"]
  K -- yes --> L["Swap OWNER role, audit, notify both"]
```

**5. Business rules and validations**
1. Only ACTIVE employees can be added (`PRJ_MEMBER_INVALID`). Maximum 200 current members (`PRJ_MEMBER_LIMIT`). 1..50 ids per request.
2. Adding an existing current member is skipped (reported in `skipped`), not an error. Re-adding a former member creates a new membership period (history rows are never reused).
3. Membership is time-bounded (`JoinedOn`, `LeftOn`); removal sets `LeftOn` (soft). Historic logs and reports keep the person's attribution (scenario 80).
4. The owner cannot be removed (`PRJ_OWNER_REMOVAL`); ownership must be transferred first.
5. A member with open tasks (TODO, IN_PROGRESS, BLOCKED, IN_REVIEW) assigned to them cannot be removed (`PRJ_MEMBER_HAS_OPEN_TASKS`, count in the response); a manager must reassign (TSK-04) first.
6. Transfer owner: new owner must be a current member, ACTIVE, and hold `projects.manage`; old owner stays as MEMBER. Done by `PUT /projects/{id}/owner`. A manager who loses ownership loses `projects.manage` scope on the project immediately.
7. If the owner is deactivated (EMP-03) the project is flagged `needsOwner` (shown to admins in the list); admin assigns a new owner.
8. Changes are rejected on ARCHIVED projects (`PRJ_READ_ONLY`); allowed on others (including COMPLETED for access to reports).
9. Added members are notified (NTF); removed members lose visibility of the project via scope; their historic logs remain visible to those with scope.
10. Audit `PROJECT_MEMBER_ADDED`, `PROJECT_MEMBER_REMOVED`, `PROJECT_OWNER_CHANGED`. Requests carry the project's `If-Match` only for owner transfer.

**6. UI states.** Loading, empty (owner always exists so only filtered empty), error, forbidden (read-only table for `projects.view` holders: no add/remove buttons), conflict, optimistic remove disabled (server decides).

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/projects/{id}/members | `projects.view` | `includeFormer, page` | paged members with `openTaskCount` | RESOURCE_NOT_FOUND |
| POST | /api/v1/projects/{id}/members | `projects.members.manage` | `{ employeeIds[] }` | 200 `{ added[], skipped[] }` | PRJ_MEMBER_INVALID, PRJ_MEMBER_LIMIT, PRJ_READ_ONLY, PERMISSION_DENIED |
| DELETE | /api/v1/projects/{id}/members/{employeeId} | `projects.members.manage` | none | 204 | PRJ_OWNER_REMOVAL, PRJ_MEMBER_HAS_OPEN_TASKS, PRJ_READ_ONLY, RESOURCE_NOT_FOUND |
| PUT | /api/v1/projects/{id}/owner | `projects.members.manage` | `{ ownerId }`, `If-Match` | 200 project | PRJ_OWNER_NOT_ALLOWED, CONCURRENCY_CONFLICT |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| PRJ-S32 | Given an owner manager, when adding 2 active employees, then both become members, are notified, and audit PROJECT_MEMBER_ADDED exists | Integration |
| PRJ-S33 | Given an inactive employee id, when adding, then PRJ_MEMBER_INVALID and no one is added (atomic) | Integration |
| PRJ-S34 | Given an existing member, when added again, then skipped and no duplicate row | Unit |
| PRJ-S35 | Given 200 current members, when adding 1, then PRJ_MEMBER_LIMIT; 199 -> add 1 succeeds | Unit |
| PRJ-S36 | Given a former member, when re-added, then a new membership period starts and the old period is unchanged | Unit |
| PRJ-S37 | Given the owner, when removing them, then PRJ_OWNER_REMOVAL | Unit |
| PRJ-S38 | Given a member with 3 open tasks, when removing, then PRJ_MEMBER_HAS_OPEN_TASKS (count 3); after reassigning, removal succeeds | Integration |
| PRJ-S39 | Given a removed member, when viewing the project's past logs, then their name and hours remain attributed | Integration |
| PRJ-S40 | Given a manager who does not own the project, when adding members, then 403; admin succeeds | Integration |
| PRJ-S41 | Given an ARCHIVED project, when adding or removing, then PRJ_READ_ONLY | Unit |
| PRJ-S42 | Given a non-member candidate, when transferring ownership, then PRJ_OWNER_NOT_ALLOWED; a member lacking projects.manage also rejected | Unit |
| PRJ-S43 | Given a transfer, when completed, then the new owner is OWNER, the old owner is MEMBER, and the old owner (manager) can no longer edit the project | Integration |
| PRJ-S44 | Given the owner employee is deactivated, when listing as admin, then the project shows needsOwner | Integration |
| PRJ-S45 | Given a developer member, when opening Members, then the table is read-only without add/remove controls | Component |
| PRJ-S46 | Given a removal blocked by open tasks, when the response arrives, then the alert shows the count with a link to filtered tasks | Component |
| PRJ-S47 | Given two admins add the same person concurrently, when both complete, then exactly one membership exists | Integration |

---

## PRJ-04 Status lifecycle: Planned, Active, On Hold, Completed, Archived

**1. Purpose.** Move a project through its lifecycle with guarded transitions that control what work is still allowed.

**2. Actors and permissions.** `projects.manage` (manager: own, admin: all).

**3. Wireframe** (status control in the project header; transition dialog)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Billing Revamp  (BILL)  [StatusBadge ACTIVE]   [ Change status v ]      |
|   Menu (only valid next states, e.g. for ACTIVE): Put on hold | Complete project     |
+--------------------------------------------------------------------------------------+
Complete dialog [ConfirmDialog]:
| Complete "Billing Revamp"?                                                           |
| 5 tasks are still open (TODO 2, IN_PROGRESS 2, IN_REVIEW 1).                         |
| ( ) Cancel the open tasks automatically   ( ) Go back and finish them                |
| Reason (required to reopen later): [ optional note ]                                 |
|                                                   [Cancel]  [Complete project]       |
Reopen dialog: | Reopen project? Reason * [ ________ ] (1-500)   [Cancel] [Reopen]       |
Transition map:  PLANNED -> ACTIVE | ARCHIVED
                 ACTIVE -> ON_HOLD | COMPLETED
                 ON_HOLD -> ACTIVE | COMPLETED | ARCHIVED
                 COMPLETED -> ACTIVE (reopen) | ARCHIVED
                 ARCHIVED -> status before archive (unarchive)
```

**4. Flow**

```mermaid
flowchart TD
  A["Choose new status"] --> B["POST /projects/{id}/status with If-Match"]
  B --> C{"Transition allowed from current?"}
  C -- no --> C1["409 PRJ_INVALID_TRANSITION"]
  C -- yes --> D{"Target COMPLETED?"}
  D -- yes --> E{"Open tasks?"}
  E -- yes --> F{"cancelOpenTasks true?"}
  F -- no --> F1["409 PRJ_OPEN_TASKS_EXIST with counts"]
  F -- yes --> G["Cancel open tasks with system reason, close their blockers"]
  E -- no --> H["Apply"]
  G --> H
  D -- no --> I{"Target ACTIVE from COMPLETED?"}
  I -- yes --> J{"Reason given?"}
  J -- no --> J1["400 PRJ_REASON_REQUIRED"]
  J -- yes --> H
  I -- no --> H
  H --> K["Persist, history row, audit, notify members"]
```

**5. Business rules and validations**
1. Allowed transitions are exactly the map above, enforced by a `ProjectStateMachine` with a table; anything else -> `PRJ_INVALID_TRANSITION`. Same-status requests -> `PRJ_INVALID_TRANSITION`.
2. `PLANNED -> ACTIVE` requires `startDate` set (always true) and at least the owner as member (always true); no other guard.
3. `-> COMPLETED` requires zero open tasks (TODO, IN_PROGRESS, BLOCKED, IN_REVIEW) unless `cancelOpenTasks=true`, in which case each is moved to CANCELLED by the system with reason `PROJECT_COMPLETED`, open blockers are closed with note `TASK_CANCELLED`, and the count is in the audit entry.
4. `COMPLETED -> ACTIVE` (reopen) requires `reason` 1-500 chars (`PRJ_REASON_REQUIRED`); `reason` is optional (0-500) for every other transition.
5. `-> ARCHIVED` stores `statusBeforeArchive`; unarchive (`POST /projects/{id}/unarchive`) restores that status. Archived projects disappear from default lists and pickers but stay reachable by URL for those with scope.
6. `ON_HOLD` effects follow the Project work policy table (no new tasks; transitions only to CANCELLED; logs allowed). `COMPLETED` and `ARCHIVED` reject new logs (`PRJ_NOT_ACCEPTING_WORK`), which the LOG module surfaces as scenario 13 "project must be reopened".
7. Each change appends a `ProjectStatusHistory` row (from, to, by, at, reason) and writes audit `PROJECT_STATUS_CHANGED`; members receive a notification.
8. `endDate` is not auto-modified; completing before `endDate` is allowed.
9. Transition endpoint requires `If-Match`.
10. A project whose owner is inactive can still be moved by an admin.

**6. UI states.** Menu shows only valid targets (from `GET /projects/{id}` `allowedTransitions`); dialog loading of open-task counts; error codes mapped to inline text; conflict banner; forbidden hides the control.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/projects/{id}/status | `projects.manage` | `{ toStatus, reason?, cancelOpenTasks? }`, `If-Match` | 200 project + `cancelledTaskCount` | PRJ_INVALID_TRANSITION, PRJ_OPEN_TASKS_EXIST, PRJ_REASON_REQUIRED, CONCURRENCY_CONFLICT, PERMISSION_DENIED |
| POST | /api/v1/projects/{id}/unarchive | `projects.manage` | `If-Match` | 200 project | PRJ_INVALID_TRANSITION |
| GET | /api/v1/projects/{id}/status-history | `projects.view` | paging | list | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| PRJ-S48 | Given the transition matrix, when every (from,to) pair is tried, then only the 9 allowed pairs succeed and all others return PRJ_INVALID_TRANSITION | Unit |
| PRJ-S49 | Given PLANNED, when activating, then ACTIVE, history row and notification created | Integration |
| PRJ-S50 | Given ACTIVE with open tasks, when completing without cancelOpenTasks, then PRJ_OPEN_TASKS_EXIST with per-status counts | Integration |
| PRJ-S51 | Given ACTIVE with open tasks, when completing with cancelOpenTasks, then tasks are CANCELLED with system reason, blockers closed, audit has the count | Integration |
| PRJ-S52 | Given COMPLETED, when reopening without reason, then PRJ_REASON_REQUIRED; with a 500-char reason succeeds; 501 fails | Unit |
| PRJ-S53 | Given ON_HOLD, when creating a task, then PRJ_NOT_ACCEPTING_WORK; creating a work log succeeds | Integration |
| PRJ-S54 | Given COMPLETED, when creating a work log, then PRJ_NOT_ACCEPTING_WORK (surfaced by LOG) | Integration |
| PRJ-S55 | Given ARCHIVED from ON_HOLD, when unarchiving, then status returns to ON_HOLD | Unit |
| PRJ-S56 | Given an archived project, when listing by default and in pickers, then hidden; by direct URL, visible read-only to those in scope | Integration |
| PRJ-S57 | Given a manager who does not own the project, when changing status, then 403 | Integration |
| PRJ-S58 | Given a stale ETag, when changing status, then CONCURRENCY_CONFLICT and no tasks cancelled | Integration |
| PRJ-S59 | Given the same status requested, when changing, then PRJ_INVALID_TRANSITION | Unit |
| PRJ-S60 | Given a cancelOpenTasks failure midway (simulated exception), when completing, then everything rolls back and the project stays ACTIVE | Integration |
| PRJ-S61 | Given the header menu, when rendered for ACTIVE, then it offers only On hold and Complete (Archive is not offered because ACTIVE -> ARCHIVED is not allowed) | Component |
| PRJ-S62 | Given a status change, when finished, then every current member has a notification and the history shows actor and reason | Integration |

---

## PRJ-05 Project overview: progress, effort, estimate vs actual, blockers

**1. Purpose.** One screen answering "how is this project going?": progress, effort, estimate vs actual, task mix and blockers.

**2. Actors and permissions.** `projects.view` (members, owner managers, admin, reviewer). Per-member effort additionally follows `worklogs.view` scope (self/team/all). Blocker panel follows `blockers.view` scope.

**3. Wireframe** (route `/projects/{id}`, tab "Overview"; tabs: Overview | Members (PRJ-03) | Tasks (TSK-01 filtered) | Report (RPT-02 link))

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Billing Revamp (BILL) [StatusBadge ACTIVE] [Internal]  Owner: Ravi Rao  |
|   actions: [Edit] [Change status v]      (gated)                                     |
| Tabs: [Overview] [Members] [Tasks] [Report]                                          |
+--------------------------------------------------------------------------------------+
| KPI row                                                                              |
| [Progress 62%]  [Logged 310 h]  [Estimate 420 h]  [Variance -26%]  [Open blockers 3] |
|  progress bar [=========-------]   Overrun tasks: 2 (!)   Due: 2026-06-30 (in 192 d)  |
+--------------------------------------------------------------------------------------+
| Tasks by status            | Estimate vs actual by task (top 5 overrun)               |
| TODO         ##### 12      | Task              Est   Act    %                     |
| IN_PROGRESS  ####   9      | BILL-14 Rounding   6    9.5  158% (!)                 |
| BLOCKED      ##     3      | BILL-22 Tax calc   8    9.8  122% (!)                 |
| IN_REVIEW    #      2      +----------------------------------------------------------+
| COMPLETED    ###### 21     | Effort by member (scope-limited)                         |
| CANCELLED    #      1      | Asha V  120 h | Dev P  98 h | You  --                    |
+----------------------------+----------------------------------------------------------+
| Open blockers (top 5 by age)  Severity | Task     | Type        | Age   | Owner       |
|   HIGH  | BILL-18 | ACCESS      | 5 d  (!)  | IT team      [View all blockers]         |
+--------------------------------------------------------------------------------------+
Empty (new project): [EmptyState] "No tasks yet"  [PermissionGate tasks.manage][Add task]
Loading: each card [Skeleton] independently. Error per card: [ErrorState] [Retry]
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /projects/{id}"] --> B["GET /projects/{id}"]
  B --> C{"Found within scope?"}
  C -- no --> C1["404 page"]
  C -- yes --> D["Render header, then GET /projects/{id}/overview"]
  D --> E{"Overview ok?"}
  E -- "5xx" --> E1["Cards show ErrorState with retry, header stays"]
  E -- yes --> F["Render KPIs, task mix, overruns"]
  F --> G{"Has worklogs.view for others?"}
  G -- no --> G1["Effort by member shows only own row"]
  G -- yes --> G2["Show members in scope"]
  F --> H{"Has blockers.view?"}
  H -- no --> H1["Hide blockers card"]
  H -- yes --> H2["Show top 5 open blockers"]
```

**5. Business rules and validations**
1. **Progress %** = (sum of `estimateHours` of COMPLETED tasks) / (sum of `estimateHours` of all non-CANCELLED tasks) x 100, rounded to a whole number half-up, using only top-level tasks plus sub-tasks without parent double counting (parents' own estimate is replaced by the sum of children when children exist). If total estimate = 0, fall back to count of COMPLETED / count of non-CANCELLED tasks. If there are no non-CANCELLED tasks, progress = 0.
2. **Logged hours** = sum of work-log minutes against the project's tasks / 60, including time of former assignees; soft-deleted logs excluded.
3. **Variance %** = (actual - estimate) / estimate x 100 when estimate > 0 (project estimate if set, else sum of task estimates); otherwise `null` shown as "-".
4. **Overrun** per task: actual > 120% of the task estimate (strict) and estimate > 0. The overview lists the top 5 by overrun percentage.
5. Task status counts cover all six statuses; CANCELLED is shown but excluded from progress.
6. Effort by member is returned only for members the caller may see under `worklogs.view` (self / team / all). A developer therefore sees only their own row plus a combined "Others" figure is **not** shown (avoids back-computation).
7. Blocker panel needs `blockers.view`; open blockers are those not RESOLVED, sorted by severity then age; age counted in working days by the shared calendar service (LVE-05).
8. All numbers come from `IProjectMetricsQuery` (SQL read model, no N+1), cached 60 s per project (PLT-09) and invalidated on task/log/blocker events; response includes `asOfUtc`.
9. Dates: due-in-days uses the owner's office time zone (PLT-07).
10. Archived projects still render the overview in read-only mode with an "Archived" banner.

**6. UI states.** Per-card skeletons; per-card error with retry; empty project; forbidden (page 403 only when no `projects.view`); stale: "Updated 2 min ago [Refresh]" using `asOfUtc`; no data for period: values 0, never NaN.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/projects/{id}/overview | `projects.view` (+ scoped sections by `worklogs.view`, `blockers.view`) | none | `{ asOfUtc, progressPct, loggedHours, estimateHours, variancePct, taskCounts{status:n}, overrunTasks[], effortByMember[], openBlockers[], blockerTotal }` | RESOURCE_NOT_FOUND, PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| PRJ-S63 | Given tasks (est 10 done, est 10 open), when computing progress, then 50 | Unit |
| PRJ-S64 | Given CANCELLED tasks, when computing progress, then they are excluded from numerator and denominator | Unit |
| PRJ-S65 | Given all tasks lack estimates (2 of 4 done), when computing, then progress 50 by count | Unit |
| PRJ-S66 | Given no tasks, when computing, then progress 0 and no division error | Unit |
| PRJ-S67 | Given a parent with 2 sub-tasks, when computing, then the parent's own estimate is not double counted | Unit |
| PRJ-S68 | Given progress 62.5 and 62.4, when rounding, then 63 and 62 (half-up) | Unit |
| PRJ-S69 | Given actual 120.0 vs 120.1 percent of estimate, when flagging, then no flag / flagged | Unit |
| PRJ-S70 | Given logs by a former assignee and soft-deleted logs, when summing, then former assignee time is included and deleted logs excluded | Integration |
| PRJ-S71 | Given a developer member, when requesting overview, then effortByMember has only their row | Integration |
| PRJ-S72 | Given a manager, when requesting, then effortByMember has team members only; an admin sees all members | Integration |
| PRJ-S73 | Given a user without blockers.view, when requesting, then openBlockers and blockerTotal are absent | Integration |
| PRJ-S74 | Given a user not in scope, when requesting, then 404 | Integration |
| PRJ-S75 | Given a new task or log, when the overview is requested again, then cache is invalidated and numbers update | Integration |
| PRJ-S76 | Given 5000 tasks and 100k logs, when requesting, then it completes within the performance budget (p95 < 500 ms) using a single aggregated query | Integration |
| PRJ-S77 | Given one card fails with 500, when rendered, then other cards still show and only that card offers Retry | Component |
| PRJ-S78 | Given an empty project, when rendered, then EmptyState shows Add task only with tasks.manage | Component |
| PRJ-S79 | Given an archived project, when opened, then the read-only banner shows and Edit/Change status controls are absent | Component |
| PRJ-S80 | Given the Tasks tab, when selected, then the list is the TSK-01 list pre-filtered by projectId with the filter chip removable only to widen within scope | Component |
