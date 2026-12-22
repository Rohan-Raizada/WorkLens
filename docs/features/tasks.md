# TSK: Tasks (work items)

Features: TSK-01 .. TSK-09. Cross-module conventions (error envelope, 404-vs-403 scope rule, ETag concurrency, paging, audit, team scope) are in `authentication-and-session.md` section 0. Project status effects come from the work-policy table in `projects.md`. Scenario IDs `TSK-Snn` are numbered across this file.

## Data model summary

| Field | Rule |
|---|---|
| `id`, `key` | `key` = project code + `-` + per-project sequence, e.g. `BILL-142`; immutable, kept when a task moves project (old key stays resolvable via `TaskKeyAlias`) |
| `title` | 3-200 chars, trimmed |
| `description` | 0-10000 chars, Markdown, sanitised on output |
| `projectId` | project must accept tasks (PRJ work policy) |
| `categoryId` | active work category (CFG-01) |
| `priority` | `LOW`, `MEDIUM` (default), `HIGH`, `CRITICAL` (enum `TaskPriority`) |
| `status` | `TODO`, `IN_PROGRESS`, `BLOCKED`, `IN_REVIEW`, `COMPLETED`, `CANCELLED` (enum `ProjectTaskStatus`) |
| `estimateHours` | optional, 0.25-1000, step 0.25 |
| `dueDate` | optional `DateOnly` |
| `assigneeId` | optional, ACTIVE current member of the project |
| `parentTaskId` | optional, one level only (TSK-06) |
| `source` | `MANUAL` or `QUICK_CREATE` (TSK-08) |
| `statusBeforeBlock` | set by the blocker module, used to restore status |
| `rowVersion` | optimistic concurrency |

### Allowed status transitions (single `TaskStateMachine`, table driven)

Actors: **A** = assignee holding `tasks.transition`; **M** = caller holding `tasks.transition` with team scope over the assignee (manager); **S** = system only (BLK module / PRJ module). "Reason" = 1-500 chars required.

| From \ To | TODO | IN_PROGRESS | BLOCKED | IN_REVIEW | COMPLETED | CANCELLED |
|---|---|---|---|---|---|---|
| TODO | - | A, M (needs assignee) | S | no | no | M, reason |
| IN_PROGRESS | A, M | - | S | A, M (optional review) | A, M | M, reason |
| BLOCKED | no | S (restore previous) | - | S (restore previous) | no | M, reason |
| IN_REVIEW | no | A, M (changes requested) | S | - | A, M | M, reason |
| COMPLETED | no | A, M (reopen, reason) | no | no | - | no |
| CANCELLED | M (reopen, reason) | no | no | no | no | - |

Review is **optional**: a task of any type (task, bug, story and so on) may go from IN_PROGRESS straight to COMPLETED, or through IN_REVIEW when the team wants a review step.

`BLOCKED -> TODO` also exists for restore (S) when the previous status was TODO. Any pair not listed is `TASK_INVALID_TRANSITION`. Project effects: ON_HOLD projects allow only `-> CANCELLED`; COMPLETED/ARCHIVED projects allow none (`PRJ_NOT_ACCEPTING_WORK`).

**Guards** (evaluated after the table, in this order): `TASK_ASSIGNEE_REQUIRED` (to IN_PROGRESS), `TASK_REASON_REQUIRED`, `TASK_HAS_OPEN_BLOCKERS` (to COMPLETED), `TASK_OPEN_SUBTASKS` (to COMPLETED: all children COMPLETED or CANCELLED), `TASK_BLOCKED_BY_LINKED_TASK` (to COMPLETED: no BLOCKS-linked task still open), `PRJ_NOT_ACCEPTING_WORK`.

**Flags** (non-blocking, returned in `flags[]`): `TASK_OVERRUN` (actual > 120% of estimate, strict), `TASK_LOW_EFFORT` (completed with actual < 50% of estimate), `TASK_NO_ESTIMATE`.

---

## TSK-01 Task list with filters, saved views, pagination

**1. Purpose.** Find and triage tasks across the user's visible projects, and keep favourite filter sets as saved views.

**2. Actors and permissions.** `tasks.view`. Scope: developer and manager = tasks of projects they can see (member, or member/team for managers); admin and reviewer = all. Saved views are personal and need `tasks.view`.

**3. Wireframe** (route `/tasks`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Tasks                  [List|Board] toggle      [ + New task ] (gated)  |
| Saved view [ My open tasks v ] [Save view] [Update] [Delete]       (list/board)      |
| [FilterBar]                                                                          |
| Search [ title or key ]  Project [All v]  Assignee [Me|Anyone|Unassigned v]          |
| Status [x]TODO [x]IN_PROGRESS [x]BLOCKED [x]IN_REVIEW [ ]COMPLETED [ ]CANCELLED      |
| Priority [All v]  Category [All v]  Due [Any|Overdue|This week v]  [ ] Overrun only  |
+--------------------------------------------------------------------------------------+
| [DataTable] (sortable headers, row select none)                                      |
| Key  | Title  | Project | Status | Pri  | Assignee | Est | Act | Due  |
| BILL-14 | Fix invoice rounding | BILL | (IP) | HIGH | A. Verma | 6 | 9.5! | 12-18 (!) |
| BILL-31 | Add tax report  | BILL  | (TD)  | MED  | -  | 8  | 0  | -  |
| CRM-7  | Migrate contacts  | CRM  | (BL)  | CRIT  | D. Patel | 12  | 4  | 12-30  |
|  (!) overdue = due < today and not COMPLETED/CANCELLED; "!" after Act = overrun flag |
+--------------------------------------------------------------------------------------+
| 1-25 of 61   Rows [25 v]                              [< Prev] 1 2 3 [Next >]        |
Empty: [EmptyState] "No tasks match" [Clear filters]  | none at all: "No tasks yet"
Save view dialog: Name * [ ______ ] (1-50)  [ ] Make default      [Cancel] [Save]
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /tasks"] --> B{"Query string present?"}
  B -- no --> B1["Apply default saved view or default filters"]
  B -- yes --> B2["Validate filters against schema"]
  B1 --> C["GET /tasks"]
  B2 --> C
  C --> D{"Result"}
  D -- 400 --> D1["Drop invalid params, toast"]
  D -- "5xx" --> D2["ErrorState, retry"]
  D -- "200 empty" --> D3["EmptyState"]
  D -- "200 items" --> E["Render table"]
  E --> F["Save view"]
  F --> G{"Name valid and under 20 views?"}
  G -- no --> G1["409 TSK_VIEW_NAME_DUPLICATE / 400 TSK_VIEW_LIMIT"]
  G -- yes --> H["POST /tasks/views, select it"]
```

**5. Business rules and validations**
1. Filters: `q` (2-100 chars; matches title and key, case-insensitive), `projectId[]`, `assigneeId` or `assignee=me|unassigned`, `status[]`, `priority[]`, `categoryId[]`, `due=overdue|thisWeek|none`, `overrun=true`, `parentOnly`. Default: `status=TODO,IN_PROGRESS,BLOCKED,IN_REVIEW`. Unknown values -> `VALIDATION_FAILED`.
2. Sort whitelist: `key`, `title`, `status`, `priority` (CRITICAL first), `assignee`, `estimate`, `actual`, `dueDate`, `updatedAt`. Default `priority:desc,dueDate:asc`. Stable tie-break on `id`.
3. Scope is applied in the query (specification) so counts are right; a `projectId` outside scope yields an empty result, never an error or leak.
4. "Overdue" = `dueDate < today` in the project owner's office time zone and status not COMPLETED/CANCELLED; "thisWeek" uses the configured week start (CFG-03).
5. Actual hours = sum of non-deleted work log minutes / 60 (rounded to 2 decimals); overrun flag per rule in the header.
6. Saved views: stored `{ name, filtersJson, sort, isDefault }`. `name` 1-50 chars, unique per user (case-insensitive, `TSK_VIEW_NAME_DUPLICATE`); max 20 per user (`TSK_VIEW_LIMIT`); `filtersJson` validated against the filter schema with a `schemaVersion` (invalid or unknown keys rejected, stale ones dropped on load); at most one default; views only affect the owner.
7. A saved view that references a project the user can no longer see still loads; the missing filter is dropped with a notice.
8. Filters are mirrored in the URL; selecting a view rewrites the URL.
9. Paging per conventions; export is not part of this feature.
10. Rows show an overrun flag, overdue marker and BLOCKED badge without extra requests (list DTO contains these booleans).

**6. UI states.** Loading skeleton; empty (filtered / none); error with retry; forbidden 403 page; stale rows (refetch on focus after 2 min, with an "Updated" timestamp); deleted default view falls back to built-in default.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/tasks | `tasks.view` | filters above, `sort`, `page`, `pageSize` | paged `{ id, key, title, project, status, priority, assignee, estimateHours, actualHours, dueDate, flags[] }` | VALIDATION_FAILED, PERMISSION_DENIED |
| GET | /api/v1/tasks/views | `tasks.view` | none | list of own views | PERMISSION_DENIED |
| POST | /api/v1/tasks/views | `tasks.view` | `{ name, filters, sort, isDefault }` | 201 view | TSK_VIEW_NAME_DUPLICATE, TSK_VIEW_LIMIT, VALIDATION_FAILED |
| PUT | /api/v1/tasks/views/{viewId} | `tasks.view` | same + `If-Match` | 200 | TSK_VIEW_NAME_DUPLICATE, RESOURCE_NOT_FOUND, CONCURRENCY_CONFLICT |
| DELETE | /api/v1/tasks/views/{viewId} | `tasks.view` | none | 204 | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S01 | Given a developer member of projects A and B only, when listing, then tasks of A and B appear and none from C | Integration |
| TSK-S02 | Given a manager whose team member is on project C, when listing, then C's tasks appear | Integration |
| TSK-S03 | Given an admin or reviewer, when listing, then all projects' tasks appear | Integration |
| TSK-S04 | Given no filters, when listing, then only open statuses return, sorted by priority then due date | Integration |
| TSK-S05 | Given assignee=me and assignee=unassigned, when listing, then each returns the matching set | Integration |
| TSK-S06 | Given due=overdue with a task due yesterday TODO and one due yesterday COMPLETED, when listing, then only the TODO appears | Integration |
| TSK-S07 | Given actual 7.2 h on a 6 h estimate and 7.21 h, when flagging, then not flagged (exactly 120%) and flagged | Unit |
| TSK-S08 | Given q of 1 or 101 chars, when listing, then VALIDATION_FAILED; 2 and 100 pass | Unit |
| TSK-S09 | Given projectId outside scope, when listing, then empty list and no error | Integration |
| TSK-S10 | Given a caller without tasks.view, when listing, then 403 | Integration |
| TSK-S11 | Given a view name of 50 vs 51 chars, when saving, then ok / VALIDATION_FAILED | Unit |
| TSK-S12 | Given an existing view "My open", when saving "my OPEN", then TSK_VIEW_NAME_DUPLICATE; another user can use the name | Integration |
| TSK-S13 | Given 20 views, when saving the 21st, then TSK_VIEW_LIMIT | Integration |
| TSK-S14 | Given a second default view saved, when completed, then the first is no longer default | Unit |
| TSK-S15 | Given user A's view id, when user B deletes it, then 404 | Integration |
| TSK-S16 | Given a saved view referencing a project the user lost access to, when loaded, then the filter is dropped with a notice and the list still loads | Component |
| TSK-S17 | Given filters in the URL, when reloading, then the same filters, sort and page restore and the matching view name shows | Component |
| TSK-S18 | Given zero results vs zero tasks overall, when rendered, then the two EmptyStates show | Component |

---

## TSK-02 Kanban board (drag between valid statuses) (P2)

**1. Purpose.** See and move tasks visually by status, only along transitions the rules allow.

**2. Actors and permissions.** `tasks.view` to see; `tasks.transition` to move (assignee for own cards, manager for team cards). Same scope as TSK-01.

**3. Wireframe** (route `/tasks?view=board`)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] Tasks   [List|Board]      Project [Billing Revamp v] *  Assignee [Me v]  |
| [FilterBar] same filters as TSK-01      [ ] Show cancelled                           |
+--------------------------------------------------------------------------------------+
| TODO (12)     | IN_PROGRESS (9)| BLOCKED (3)   | IN_REVIEW (2) | COMPLETED (21)      |
| +-----------+ | +-----------+  | +-----------+ | +-----------+ | +-----------+       |
| |BILL-31    | | |BILL-14 (!)|  | |CRM-7  [x] | | |BILL-18    | | |BILL-02    |       |
| |Tax report | | |Rounding   |  | |Contacts   | | |Audit trail| | |Login fix  |       |
| |MED  8h  - | | |HIGH 6/9.5 |  | |CRIT 4/12  | | |LOW  3/3   | | |...        |       |
| |(avatar)   | | |(avatar)   |  | |(avatar)   | | |(avatar)   | | +-----------+       |
| +-----------+ | +-----------+  | +-----------+ | +-----------+ | [Load more (50/col)]|
| Dragging: columns that are invalid targets dim and show a "not allowed" cursor.      |
| BLOCKED column is not a drop target (system-managed): tooltip "Raise a blocker".     |
| Keyboard: card menu "Move to..." lists only valid targets (a11y alternative to drag).|
| Drop on CANCELLED or reopen from COMPLETED -> [ConfirmDialog] with Reason * field.    |
| Card = [TaskCard]: key, title, [StatusBadge], priority, est/actual, assignee, flags.  |
+--------------------------------------------------------------------------------------+
* The board works across projects (project filter optional but recommended) and caps
  each column at 50 cards per page.
```

**4. Flow**

```mermaid
flowchart TD
  A["Open board"] --> B["GET /tasks/board with filters"]
  B --> C["Render columns, each card carries allowedTransitions"]
  C --> D["User drags a card"]
  D --> E{"Target in card.allowedTransitions?"}
  E -- no --> E1["Snap back, toast TASK_INVALID_TRANSITION text"]
  E -- yes --> F{"Needs reason?"}
  F -- yes --> G["ConfirmDialog with reason"]
  F -- no --> H["Optimistic move, PATCH /tasks/{id}/status If-Match"]
  G --> H
  H --> I{"Response"}
  I -- 200 --> I1["Keep move, update card flags and counts"]
  I -- "409 conflict" --> I2["Rollback, refresh that card, ConflictBanner toast"]
  I -- "422/409 guard" --> I3["Rollback, show guard message"]
  I -- "403" --> I4["Rollback, refetch permissions"]
```

**5. Business rules and validations**
1. The board is a view over TSK-05; it contains no transition logic of its own. Drop validity is computed from the server's `allowedTransitions` per card (which already accounts for the caller's rights, project status and guards that are cheap to know); the server re-validates on PATCH.
2. Columns: TODO, IN_PROGRESS, BLOCKED, IN_REVIEW, COMPLETED, plus CANCELLED when toggled. BLOCKED is never a drop target and cards in BLOCKED cannot be dragged (except to CANCELLED by a manager via menu).
3. Per column the first 50 cards load (sorted by priority then updatedAt); "Load more" pages with a cursor; column headers show the true total.
4. Moves needing a reason (to CANCELLED, reopen from COMPLETED or CANCELLED) always open a dialog; reason 1-500.
5. Optimistic updates roll back on any failure, restoring the original position and order.
6. Concurrent change by someone else: 409 `CONCURRENCY_CONFLICT` -> card refreshed from the server and the user is told who/what changed if available.
7. A user may drag only cards they may transition (own cards for developers, team for managers); others render without drag handles (not draggable, no tooltip noise).
8. Board shows at most one swimlane level (none or by assignee); no WIP limits in P2.
9. Keyboard and screen-reader support is mandatory: card menu "Move to", live-region announcement after a move.
10. Polling or refetch on focus (2 min) keeps columns fresh; no websocket in P2.

**6. UI states.** Loading column skeletons; empty column placeholder "No tasks"; error with retry; forbidden (no `tasks.view`: 403); conflict toast; offline: drag disabled with banner.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/tasks/board | `tasks.view` | filters, `perColumn=50`, `cursor[status]` | `{ columns:[{ status, total, items[], nextCursor }] }` each item has `allowedTransitions[]` | VALIDATION_FAILED |
| PATCH | /api/v1/tasks/{id}/status | `tasks.transition` | see TSK-05 | see TSK-05 | see TSK-05 |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S19 | Given an assignee, when dragging own TODO card to IN_PROGRESS, then the card moves, the PATCH succeeds, and column counts update | Component |
| TSK-S20 | Given a card in IN_PROGRESS, when dragging to COMPLETED, then the drop is refused client-side (not an allowed transition) and a message shows | Component |
| TSK-S21 | Given a forged PATCH IN_PROGRESS to COMPLETED, when sent, then 409 TASK_INVALID_TRANSITION | Integration |
| TSK-S22 | Given the BLOCKED column, when dragging any card onto it, then it is not a valid target and no request is sent | Component |
| TSK-S23 | Given a card in BLOCKED, when attempting to drag it, then it cannot be picked up | Component |
| TSK-S24 | Given a manager dragging a team member's card to CANCELLED, when dropped, then a reason dialog appears and empty reason keeps Confirm disabled | Component |
| TSK-S25 | Given a developer viewing a colleague's card, when rendered, then no drag handle is present | Component |
| TSK-S26 | Given the server rejects the move (guard), when the response arrives, then the card returns to its original column and position | Component |
| TSK-S27 | Given another user moved the card meanwhile, when dropping, then 409 CONCURRENCY_CONFLICT, rollback, and the card refreshes | Component |
| TSK-S28 | Given a column with 120 tasks, when loading, then 50 render, header shows 120, Load more fetches the next 50 without duplicates | Integration |
| TSK-S29 | Given keyboard-only use, when using Move to..., then only valid targets are listed and the move is announced in a live region | Component |
| TSK-S30 | Given the board and list with identical filters, when compared, then the same task set appears | Integration |
| TSK-S31 | Given Show cancelled is off, when rendered, then no CANCELLED column; toggling shows it | Component |
| TSK-S32 | Given offline, when dragging, then drag is disabled with the banner | Component |

---

## TSK-03 Create and edit task

**1. Purpose.** Capture a work item with enough detail to plan and track, and keep it accurate.

**2. Actors and permissions.** `tasks.manage` (developer and manager: projects they belong to or own; scope = project). Admin and reviewer do not hold it. Assignee choice here is limited by TSK-04.

**3. Wireframe** (routes `/projects/{id}/tasks/new`, `/tasks/new`, `/tasks/{id}/edit`; shared `[TaskForm]`, also opened as a drawer from the list)

```text
+--------------------------------------------------------------------------------------+
| [PageHeader] New task                                                                |
| [FormField] Project *   [ Billing Revamp v ]  (only projects accepting tasks)        |
| [FormField] Title *     [ Fix invoice rounding ________________ ] 24/200             |
| [FormField] Description [ markdown editor [Write|Preview] ........................ ]  |
| [FormField] Category *  [ Bug fixing v ]   [FormField] Priority [ Medium v ]         |
| [FormField] Estimate (h)[ 6 ] step 0.25     [FormField] Due date [ 2026-12-30 ]      |
| [FormField] Assignee    [ Asha Verma v ] (members only; see TSK-04)                  |
| [FormField] Parent task [ none v ] (sub-task, TSK-06)                                |
| [Alert warning] A similar open task exists: BILL-09 "Invoice rounding issue" [Open]  |
|  [Cancel]  [Create task]  [Create and add another]|
+--------------------------------------------------------------------------------------+
Edit mode: key shown read-only; COMPLETED/CANCELLED -> read-only banner "Reopen to edit";
           [ConflictBanner] on stale; moving project shows [ConfirmDialog] (rule 9).
```

**4. Flow**

```mermaid
flowchart TD
  A["Open form"] --> B["Fill fields"]
  B --> C{"Client validation?"}
  C -- no --> C1["Inline errors"]
  C -- yes --> D["POST /projects/{pid}/tasks or PUT /tasks/{id}"]
  D --> E{"Server checks"}
  E -- "no permission or not member" --> E1["403 / 404"]
  E -- "project not accepting tasks" --> E2["409 PRJ_NOT_ACCEPTING_WORK"]
  E -- "category inactive" --> E3["400 TASK_CATEGORY_INVALID"]
  E -- "assignee not member" --> E4["400 TASK_ASSIGNEE_INVALID"]
  E -- "read-only status" --> E5["409 TASK_READ_ONLY_STATUS"]
  E -- stale --> E6["409 CONCURRENCY_CONFLICT"]
  E -- ok --> F["Persist, status TODO, key allocated, history row, audit"]
  F --> G["201 / 200, notify assignee if set"]
```

**5. Business rules and validations**
1. `title` required, trimmed, 3-200. `description` 0-10000. Both stripped of control characters; HTML is not allowed (Markdown only) and output is sanitised.
2. `projectId` required on create; project must exist in the caller's scope (else 404) and accept tasks (`PRJ_NOT_ACCEPTING_WORK`). The caller must be an owner/member of it (`tasks.manage` scope = own projects).
3. `categoryId` required, must be an **active** category (`TASK_CATEGORY_INVALID`); on edit a currently deactivated category is kept unchanged but cannot be newly selected (scenario 82).
4. `priority` default `MEDIUM`; invalid enum -> `VALIDATION_FAILED`.
5. `estimateHours` optional; if present 0.25-1000 in 0.25 steps (`TASK_ESTIMATE_INVALID`). Absent -> flag `TASK_NO_ESTIMATE` (no overrun checks).
6. `dueDate` optional; on create must be >= today in the project owner's time zone (`TASK_DUE_DATE_IN_PAST`); on edit an unchanged past date is allowed; changing to a new past date is rejected. Max 5 years ahead.
7. Status on create is always `TODO` (any supplied status is ignored by contract -> rejected as unknown field).
8. Possible duplicate: another open task in the same project with identical normalised title returns `warnings: [{ code: "TASK_DUPLICATE_TITLE", taskId }]` (non-blocking, 201/200).
9. Edit: fields editable only while status is not COMPLETED or CANCELLED (`TASK_READ_ONLY_STATUS`). Moving a task to another project: requires `tasks.manage` on both projects, target must accept tasks, the assignee must be a member of the target or is cleared (`TASK_ASSIGNEE_INVALID` otherwise unless `clearAssignee=true`), sub-tasks and links move with it only for the parent (sub-tasks cannot be moved independently, `TASK_SUBTASK_MOVE_FORBIDDEN`), logs and history follow the task, key remains and an alias is added.
10. Estimate changes after logs exist are allowed and recorded in `TaskEstimateHistory` (old, new, by, at); overrun is evaluated against the current estimate.
11. Updates need `If-Match`; audit `TASK_CREATED`, `TASK_UPDATED` (field-level diff), `TASK_MOVED_PROJECT`.
12. Create supports `Idempotency-Key`. Limit 500 open tasks per project is **not** imposed; max 1000 tasks per assignee warning is out of scope.
13. When an assignee is set at creation, they get a notification (NTF) unless it is the creator.

**6. UI states.** Loading lookups; submit spinner; dirty guard; read-only banner; conflict banner; forbidden (hide New task for users lacking `tasks.manage`); project picker lists only accepting projects; no projects -> EmptyState "Join a project to create tasks".

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/projects/{projectId}/tasks | `tasks.manage` | `{ title, description?, categoryId, priority?, estimateHours?, dueDate?, assigneeId?, parentTaskId? }` | 201 task + `warnings[]` | VALIDATION_FAILED, PRJ_NOT_ACCEPTING_WORK, TASK_CATEGORY_INVALID, TASK_ESTIMATE_INVALID, TASK_DUE_DATE_IN_PAST, TASK_ASSIGNEE_INVALID, RESOURCE_NOT_FOUND |
| PUT | /api/v1/tasks/{id} | `tasks.manage` | editable fields, optional `projectId`, `clearAssignee`, `If-Match` | 200 task + `warnings[]` | TASK_READ_ONLY_STATUS, TASK_ASSIGNEE_INVALID, TASK_SUBTASK_MOVE_FORBIDDEN, CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED, PRJ_NOT_ACCEPTING_WORK |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S33 | Given a member with valid input, when creating, then 201, status TODO, key BILL-n allocated sequentially, history and audit rows exist | Integration |
| TSK-S34 | Given title lengths 2, 3, 200, 201, when creating, then only 3 and 200 pass | Unit |
| TSK-S35 | Given estimate 0, 0.25, 1000, 1000.25, 0.3, when creating, then only 0.25 and 1000 pass | Unit |
| TSK-S36 | Given dueDate today vs yesterday on create, when saving, then accepted / TASK_DUE_DATE_IN_PAST | Unit |
| TSK-S37 | Given an existing past due date unchanged on edit, when saving other fields, then accepted | Unit |
| TSK-S38 | Given an inactive category, when creating, then TASK_CATEGORY_INVALID; when editing a task already using it without changing category, then accepted | Integration |
| TSK-S39 | Given a project in ON_HOLD, COMPLETED or ARCHIVED, when creating, then PRJ_NOT_ACCEPTING_WORK | Integration |
| TSK-S40 | Given a non-member developer, when creating in that project, then 404 (not visible); a member without tasks.manage gets 403 | Integration |
| TSK-S41 | Given an admin or reviewer, when creating, then 403 PERMISSION_DENIED | Integration |
| TSK-S42 | Given an assignee who is not a current project member, when creating, then TASK_ASSIGNEE_INVALID | Integration |
| TSK-S43 | Given an open task with the same title, when creating, then 201 plus warning TASK_DUPLICATE_TITLE | Integration |
| TSK-S44 | Given a COMPLETED task, when editing, then TASK_READ_ONLY_STATUS | Unit |
| TSK-S45 | Given two editors, when the second saves with a stale ETag, then CONCURRENCY_CONFLICT | Integration |
| TSK-S46 | Given a task with logs, when the estimate changes 6 to 10, then an estimate-history row exists and overrun is re-evaluated | Integration |
| TSK-S47 | Given a manager moves a task to another project they manage with an assignee who is not a member there, when saving, then TASK_ASSIGNEE_INVALID; with clearAssignee=true it succeeds, logs follow, key is kept and the old project's totals drop | Integration |
| TSK-S48 | Given a sub-task, when moving it alone, then TASK_SUBTASK_MOVE_FORBIDDEN | Unit |
| TSK-S49 | Given an attempt to move to a project where the caller lacks tasks.manage, when saving, then 403/404 per scope | Integration |
| TSK-S50 | Given a request body with status or key, when creating, then VALIDATION_FAILED (unknown field) | Integration |
| TSK-S51 | Given the same Idempotency-Key twice, when posted, then one task | Integration |
| TSK-S52 | Given markdown containing a script tag, when rendered in detail, then it is sanitised | Component |
| TSK-S53 | Given Create and add another, when saved, then the form resets but keeps project and category | Component |

---

## TSK-04 Assign and reassign

**1. Purpose.** Put the right person on a task and move it between people without losing time or history.

**2. Actors and permissions.** `tasks.assign`: manager = assignees inside their team scope; developer = self-assign only, and only if the system setting `tasks.selfAssign.enabled` is on (see the catalog note).

**3. Wireframe** (control on task detail header and in list row menu)

```text
+--------------------------------------------------------------------------------------+
| BILL-14 Fix invoice rounding        Assignee: [ Asha Verma v ]  [Assign to me] (gated)|
| Assignee picker [Select search v] lists: current active project members, grouped      |
|    Your team  | Other members (disabled for managers, shown greyed w/ tooltip)        |
|    Open tasks count and logged load this week next to each name                       |
| Reassign dialog [ConfirmDialog]:                                                     |
|   "Reassign from Asha Verma to Dev Patel?"                                            |
|   Logged time (9.5 h) stays with Asha's logs; future logs go to Dev.                  |
|   Note (optional, 0-500) [ ________ ]            [Cancel]  [Reassign]                 |
| Unassign: only for TODO tasks ("Remove assignee")                                    |
+--------------------------------------------------------------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["Choose assignee"] --> B["PUT /tasks/{id}/assignee with If-Match"]
  B --> C{"Caller holds tasks.assign?"}
  C -- no --> C1["403"]
  C -- yes --> D{"Self-assign by developer?"}
  D -- yes --> D1{"Setting on and task unassigned?"}
  D1 -- no --> D2["403 TASK_SELF_ASSIGN_DISABLED / 409 TASK_ALREADY_ASSIGNED"]
  D1 -- yes --> E
  D -- no --> E{"Assignee in team scope and active member?"}
  E -- no --> E1["400 TASK_ASSIGNEE_INVALID"]
  E -- yes --> F{"Task status allows?"}
  F -- "COMPLETED or CANCELLED" --> F1["409 TASK_READ_ONLY_STATUS"]
  F -- ok --> G["Save, history row, notify old and new assignee, audit"]
```

**5. Business rules and validations**
1. New assignee must be an ACTIVE current member of the task's project (`TASK_ASSIGNEE_INVALID`). A manager may only pick assignees in their team scope (`ITeamScopeProvider`); picking outside it is `TASK_ASSIGNEE_INVALID` (members shown greyed in the UI).
2. Self-assign: a caller without team scope over others holding `tasks.assign` (developer) may only set `assigneeId = self`, only when the task is unassigned (`TASK_ALREADY_ASSIGNED`) and only if the setting is on (`TASK_SELF_ASSIGN_DISABLED`).
3. Reassigning keeps status, estimate, logs and blockers. Time already logged stays attributed to the original loggers; new logs follow the work-log rules by the new assignee or any project member (scenarios 10, 6).
4. Reassigning a task in IN_PROGRESS or IN_REVIEW requires a new assignee (cannot unassign); unassign (null) is allowed only in TODO (`TASK_ASSIGNEE_REQUIRED` otherwise).
5. COMPLETED and CANCELLED tasks cannot be reassigned (`TASK_READ_ONLY_STATUS`); reopen first.
6. Reassigning to the same person is a no-op returning 200 with no history or notification (idempotent).
7. Old and new assignees and (if different) the project owner receive notifications; a task assigned by someone else shows "Assigned by X".
8. Project in ON_HOLD/COMPLETED/ARCHIVED rejects assignment (`PRJ_NOT_ACCEPTING_WORK`).
9. History row `ASSIGNEE_CHANGED` (from, to, by, at, note); audit `TASK_ASSIGNED`.
10. Requires `If-Match`. Bulk assignment is out of scope.
11. Effective `tasks.assign` check is permission-based; the self-assign setting is read through `ISystemSettings` and cached (PLT-09).

**6. UI states.** Picker loading skeleton; picker empty "No eligible members"; submit spinner; conflict banner; forbidden hides the control (or disables with tooltip); Assign to me visible only when allowed by the setting.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| PUT | /api/v1/tasks/{id}/assignee | `tasks.assign` | `{ assigneeId \| null, note? }`, `If-Match` | 200 task | TASK_ASSIGNEE_INVALID, TASK_ALREADY_ASSIGNED, TASK_SELF_ASSIGN_DISABLED, TASK_ASSIGNEE_REQUIRED, TASK_READ_ONLY_STATUS, PRJ_NOT_ACCEPTING_WORK, CONCURRENCY_CONFLICT |
| GET | /api/v1/projects/{id}/assignable-members | `tasks.assign` | `q` | list with open-task counts | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S54 | Given a manager and a team member who is a project member, when assigning, then 200, history row, both parties notified, audit TASK_ASSIGNED | Integration |
| TSK-S55 | Given a manager picking a project member outside their team, when assigning, then TASK_ASSIGNEE_INVALID | Integration |
| TSK-S56 | Given a non-member or inactive employee, when assigning, then TASK_ASSIGNEE_INVALID | Unit |
| TSK-S57 | Given setting self-assign on and an unassigned task, when a developer assigns self, then 200 | Integration |
| TSK-S58 | Given the setting off, when a developer self-assigns, then 403 TASK_SELF_ASSIGN_DISABLED | Integration |
| TSK-S59 | Given the setting on and a task assigned to someone else, when a developer self-assigns, then 409 TASK_ALREADY_ASSIGNED | Integration |
| TSK-S60 | Given a developer assigning another person, when called, then 403 | Integration |
| TSK-S61 | Given an IN_PROGRESS task, when unassigning, then TASK_ASSIGNEE_REQUIRED; for TODO it succeeds | Unit |
| TSK-S62 | Given a task with 9.5 h by Asha, when reassigned to Dev, then the 9.5 h remain on the task attributed to Asha and the actual total is unchanged | Integration |
| TSK-S63 | Given a COMPLETED task, when reassigning, then TASK_READ_ONLY_STATUS | Unit |
| TSK-S64 | Given the same assignee again, when assigning, then 200 with no new history row or notification | Unit |
| TSK-S65 | Given a project ON_HOLD, when assigning, then PRJ_NOT_ACCEPTING_WORK | Integration |
| TSK-S66 | Given a stale ETag, when assigning, then CONCURRENCY_CONFLICT | Integration |
| TSK-S67 | Given two managers assign different people simultaneously, when both save, then exactly one wins and the other receives CONCURRENCY_CONFLICT | Integration |
| TSK-S68 | Given the setting is off, when the detail renders for a developer, then Assign to me is absent | Component |
| TSK-S69 | Given out-of-team members in the picker, when a manager opens it, then they are disabled with a tooltip | Component |

---

## TSK-05 Status transitions with rule checks and history

**1. Purpose.** Move a task through its lifecycle with every rule enforced in one place and every change recorded.

**2. Actors and permissions.** `tasks.transition`: the assignee (own tasks) and managers (team scope). System transitions to/from BLOCKED are performed by the blocker module, not by a user.

**3. Wireframe** (status control on task detail, list row menu, board; history tab)

```text
+--------------------------------------------------------------------------------------+
| BILL-14  [StatusBadge IN_PROGRESS v]   Flags: (!) Overrun 158%                       |
|   dropdown shows only allowed targets (from GET /tasks/{id}/allowed-transitions):    |
|     In review                                                                        |
|     Back to to do                                                                    |
|     Cancel task...  (managers)                                                       |
| Reason dialog [ConfirmDialog]: "Reopen task?" Reason * [ ____ ] (1-500) [Cancel][OK] |
| Guard error [Alert]: "This task has 1 open blocker. Resolve it first." [View blocker]|
| History tab [DataTable]: When | By | From -> To | Reason | Source                      |
|   12-18 10:02 | A. Verma | TODO -> IN_PROGRESS | - | USER                            |
|   12-18 14:30 | system   | IN_PROGRESS -> BLOCKED | Blocker #12 raised | SYSTEM      |
+--------------------------------------------------------------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["Choose target status"] --> B["PATCH /tasks/{id}/status"]
  B --> C{"Stale ETag?"}
  C -- yes --> C1["409 CONCURRENCY_CONFLICT"]
  C -- no --> D{"Caller may transition this task?"}
  D -- no --> D1["403 PERMISSION_DENIED or 404"]
  D -- yes --> E{"Pair in transition table for this actor?"}
  E -- no --> E1["409 TASK_INVALID_TRANSITION"]
  E -- yes --> F{"Project allows?"}
  F -- no --> F1["409 PRJ_NOT_ACCEPTING_WORK"]
  F -- yes --> G{"Guards pass?"}
  G -- "assignee missing" --> G1["409 TASK_ASSIGNEE_REQUIRED"]
  G -- "reason missing" --> G2["400 TASK_REASON_REQUIRED"]
  G -- "open blockers" --> G3["409 TASK_HAS_OPEN_BLOCKERS"]
  G -- "open sub-tasks" --> G4["409 TASK_OPEN_SUBTASKS"]
  G -- "linked blocker open" --> G5["409 TASK_BLOCKED_BY_LINKED_TASK"]
  G -- ok --> H["Apply, history row, flags evaluated, audit, notify"]
  H --> I["200 task + flags"]
```

**5. Business rules and validations**
1. The transition table in the header of this file is the contract. It is implemented once in `TaskStateMachine` as data (a dictionary of from -> allowed to with actor kinds), unit-tested exhaustively over all 36 ordered pairs.
2. Developers (assignee) may only transition tasks assigned to them; managers only tasks whose assignee (or, if unassigned, the project owner relationship) is in their team scope. Everyone else: 404 if invisible, 403 if visible but not permitted.
3. Entering IN_PROGRESS requires an assignee (`TASK_ASSIGNEE_REQUIRED`). Entering IN_PROGRESS the first time sets `StartedAtUtc`; entering COMPLETED sets `CompletedAtUtc` (cleared on reopen, with a `ReopenCount` increment).
4. `-> CANCELLED` and every reopen (`COMPLETED -> IN_PROGRESS`, `CANCELLED -> TODO`) require a reason of 1-500 chars (`TASK_REASON_REQUIRED`). Cancelling a BLOCKED task or one with open blockers closes those blockers with note `TASK_CANCELLED`; sub-tasks must be terminal first or are cancelled in the same transaction when `cascade=true` (managers only).
5. `-> COMPLETED` guards: no open blockers (`TASK_HAS_OPEN_BLOCKERS`), all sub-tasks COMPLETED/CANCELLED (`TASK_OPEN_SUBTASKS`), no open linked blocking task (`TASK_BLOCKED_BY_LINKED_TASK`).
6. Completing returns flags: `TASK_OVERRUN` if actual > 120% of estimate (strict; the overrun notification to the manager is raised once per task when the threshold is first crossed by logging, not at completion), `TASK_LOW_EFFORT` if actual < 50% of a non-zero estimate (scenario 9), `TASK_NO_ESTIMATE`. Flags never block.
7. BLOCKED is entered and left only by the blocker module through `ITaskTransitionService.ApplySystemTransition`; user attempts into or out of BLOCKED return `TASK_INVALID_TRANSITION` (except cancel by manager).
8. Every transition appends an immutable `TaskStatusHistory` row (from, to, byUserId or null for system, at, reason, source USER/SYSTEM) in the same transaction as the change; history cannot be edited or deleted.
9. `GET /tasks/{id}/allowed-transitions` returns exactly the targets the caller may use now (table + rights + project policy; guards that need counts are returned as `blockedBy: [code]` so the UI can disable with a reason).
10. Reason text is stored as plain text, trimmed; control characters stripped.
11. Requires `If-Match`; the history `by` is the actor, never client supplied.
12. Notifications: assignee on manager-driven change; manager when a task moves to IN_REVIEW.
13. Audit `TASK_STATUS_CHANGED` with from, to, reason.

**6. UI states.** Dropdown loading; disabled options show reason tooltip; reason dialog validation; guard error alerts with links; conflict banner reloads task; forbidden hides the control; history empty (only created) shows "Created" row.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| PATCH | /api/v1/tasks/{id}/status | `tasks.transition` | `{ toStatus, reason?, cascade? }`, `If-Match` | 200 task + `flags[]` | TASK_INVALID_TRANSITION, TASK_ASSIGNEE_REQUIRED, TASK_REASON_REQUIRED, TASK_HAS_OPEN_BLOCKERS, TASK_OPEN_SUBTASKS, TASK_BLOCKED_BY_LINKED_TASK, PRJ_NOT_ACCEPTING_WORK, CONCURRENCY_CONFLICT, PRECONDITION_REQUIRED |
| GET | /api/v1/tasks/{id}/allowed-transitions | `tasks.transition` | none | `[{ toStatus, requiresReason, blockedBy[] }]` | RESOURCE_NOT_FOUND |
| GET | /api/v1/tasks/{id}/history | `tasks.view` | paging | list of status and assignee history rows | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S70 | Given the table, when all 36 ordered (from,to) pairs run for each actor kind, then results match the table exactly | Unit |
| TSK-S71 | Given an assigned TODO task, when the assignee moves it to IN_PROGRESS, then 200, StartedAtUtc set, history row USER | Integration |
| TSK-S72 | Given an unassigned TODO task, when moving to IN_PROGRESS, then TASK_ASSIGNEE_REQUIRED | Unit |
| TSK-S73 | Given IN_PROGRESS, when the assignee moves directly to COMPLETED (any task type: task, bug, story), then it succeeds and history records it; via IN_REVIEW also succeeds; from TODO directly to COMPLETED is TASK_INVALID_TRANSITION | Unit |
| TSK-S74 | Given IN_REVIEW, when the assignee moves back to IN_PROGRESS (changes requested), then allowed and history shows it | Integration |
| TSK-S75 | Given a task with one open blocker (status BLOCKED), when a user tries IN_PROGRESS, IN_REVIEW or COMPLETED, then TASK_INVALID_TRANSITION; a manager may cancel it with a reason and its blockers close | Integration |
| TSK-S76 | Given IN_REVIEW with an open blocker row (inconsistent data), when completing, then TASK_HAS_OPEN_BLOCKERS | Unit |
| TSK-S77 | Given a parent with an open sub-task, when completing, then TASK_OPEN_SUBTASKS; once children are terminal it succeeds | Integration |
| TSK-S78 | Given a task blocked by an open linked task, when completing, then TASK_BLOCKED_BY_LINKED_TASK | Integration |
| TSK-S79 | Given cancel with no reason, 1-char reason, 500, 501 chars, when requesting, then TASK_REASON_REQUIRED, ok, ok, VALIDATION_FAILED | Unit |
| TSK-S80 | Given COMPLETED, when the assignee reopens with a reason, then IN_PROGRESS, CompletedAtUtc cleared, ReopenCount 1; without reason fails | Integration |
| TSK-S81 | Given CANCELLED, when a developer reopens, then 403; a manager with reason succeeds to TODO | Integration |
| TSK-S82 | Given a developer transitioning a colleague's task, when requested, then 403 (or 404 if invisible) | Integration |
| TSK-S83 | Given a manager of a different team, when transitioning, then 403/404 per scope | Integration |
| TSK-S84 | Given a project ON_HOLD, when moving IN_PROGRESS to IN_REVIEW, then PRJ_NOT_ACCEPTING_WORK; to CANCELLED by manager succeeds | Integration |
| TSK-S85 | Given completion with actual 40% of estimate, when completing, then flags contain TASK_LOW_EFFORT; at exactly 50% no flag; with no estimate TASK_NO_ESTIMATE | Unit |
| TSK-S86 | Given actual 121% on completion, when completing, then TASK_OVERRUN flag but no block | Unit |
| TSK-S87 | Given every transition, when inspecting history, then rows are immutable, ordered, and carry actor and source; the system actor shows as SYSTEM | Integration |
| TSK-S88 | Given two users transition simultaneously, when the second has a stale ETag, then CONCURRENCY_CONFLICT and history has one row | Integration |
| TSK-S89 | Given allowed-transitions for an assignee on IN_PROGRESS, when fetched, then only TODO, IN_REVIEW and COMPLETED (no CANCELLED); for a manager it also includes CANCELLED with requiresReason | Integration |
| TSK-S90 | Given a guard failure, when shown, then the UI displays the guard message with a link and the status control reverts | Component |
| TSK-S91 | Given a cancel with cascade=true by a manager, when the parent has open children, then all become CANCELLED in one transaction or none on failure | Integration |
| TSK-S92 | Given a user attempts to set BLOCKED manually, when requested, then TASK_INVALID_TRANSITION | Unit |

---

## TSK-06 Sub-tasks and task links (blocks, relates to) (P2)

**1. Purpose.** Break work down into sub-tasks with rolled-up effort, and express dependencies between tasks.

**2. Actors and permissions.** `tasks.manage` to create/remove sub-tasks and links (own projects); `tasks.view` to see them.

**3. Wireframe** (task detail tab "Sub-tasks and links")

```text
+--------------------------------------------------------------------------------------+
| Sub-tasks (3)  Roll-up: Est 14 h | Actual 9.5 h | 2 of 3 done  [ + Add sub-task]|
| [DataTable] Key     | Title            | Status | Assignee | Est | Act |  (row menu)   |
|             BILL-15 | Reproduce bug    | (C)    | A. Verma | 2   | 2   |               |
|             BILL-16 | Fix rounding     | (IP)   | A. Verma | 4   | 5.5 |               |
|             BILL-17 | Add unit tests   | (TD)   | -        | 8   | 2   |               |
| Links                                                         [ + Add link ]         |
|  blocks       BILL-31  Add tax report                    (TODO)       [x remove]     |
|  is blocked by CRM-7   Migrate contacts                   (BLOCKED)    [x remove]     |
|  relates to   BILL-02  Login fix                          (COMPLETED)  [x remove]     |
| Add link dialog: Type [blocks|relates to v]  Task [ search key or title v ]  [Add]    |
+--------------------------------------------------------------------------------------+
Parent chip on a sub-task header: "Sub-task of BILL-14".  Empty: "No sub-tasks"
```

**4. Flow**

```mermaid
flowchart TD
  A["Add sub-task"] --> B["POST /projects/{pid}/tasks with parentTaskId"]
  B --> C{"Parent valid?"}
  C -- "parent is itself a sub-task" --> C1["400 TASK_SUBTASK_DEPTH_EXCEEDED"]
  C -- "parent COMPLETED or CANCELLED" --> C2["409 TASK_READ_ONLY_STATUS"]
  C -- "50 children already" --> C3["409 TASK_SUBTASK_LIMIT"]
  C -- ok --> D["Create sub-task in same project"]
  E["Add link"] --> F["POST /tasks/{id}/links"]
  F --> G{"Self, duplicate, cycle, visibility?"}
  G -- self --> G1["400 TASK_LINK_SELF"]
  G -- duplicate --> G2["409 TASK_LINK_DUPLICATE"]
  G -- cycle --> G3["409 TASK_LINK_CYCLE"]
  G -- "target not visible" --> G4["404"]
  G -- ok --> H["Create link, audit"]
```

**5. Business rules and validations**
1. One level only: a sub-task cannot have sub-tasks (`TASK_SUBTASK_DEPTH_EXCEEDED`). Max 50 sub-tasks per parent (`TASK_SUBTASK_LIMIT`). A sub-task belongs to its parent's project and cannot move independently (TSK-03 rule 9).
2. A parent that is COMPLETED or CANCELLED cannot receive new sub-tasks; reopening the parent is required.
3. Roll-up: parent `actualHours` = own logs + sum of children logs; parent `estimateHours` displayed = sum of children estimates when children exist (the parent's own estimate is kept but not double counted in project totals, see PRJ-05). Roll-up is read-time, never stored, so edits stay consistent (scenario 11).
4. Parent completion guard: all children terminal (TSK-05 rule 5). Cancelling a parent with `cascade=true` cancels children.
5. Link types: `BLOCKS` (inverse shown as "is blocked by") and `RELATES_TO` (symmetric). Same task or the same pair+type twice is rejected (`TASK_LINK_SELF`, `TASK_LINK_DUPLICATE`; for RELATES_TO the reverse direction counts as duplicate).
6. `BLOCKS` links must not form a cycle at any depth (`TASK_LINK_CYCLE`), checked by graph walk with a visited set capped at depth 50.
7. Cross-project links are allowed if the caller can view both tasks and holds `tasks.manage` on the source task's project; the target's title is shown only to viewers with scope (others see "Restricted task").
8. A task that is "blocked by" a non-terminal task cannot complete (TSK-05); this is informational for other transitions (a chip shows "Blocked by BILL-31").
9. Removing a link is immediate and audited; links of CANCELLED/COMPLETED tasks stay for history (read-only, can still be removed by managers).
10. Audit `TASK_SUBTASK_ADDED`, `TASK_LINK_ADDED`, `TASK_LINK_REMOVED`.
11. A blocker linked via BLK-05 is separate from task links; no coupling here.

**6. UI states.** Loading; empty sub-tasks and links; error retry; forbidden hides add/remove; "Restricted task" placeholders; stale warns when a linked task changed.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/projects/{pid}/tasks | `tasks.manage` | create body + `parentTaskId` | 201 | TASK_SUBTASK_DEPTH_EXCEEDED, TASK_SUBTASK_LIMIT, TASK_READ_ONLY_STATUS |
| GET | /api/v1/tasks/{id}/subtasks | `tasks.view` | none | list + `rollup{est,actual}` | RESOURCE_NOT_FOUND |
| GET | /api/v1/tasks/{id}/links | `tasks.view` | none | list `{ id, type, direction, task }` | RESOURCE_NOT_FOUND |
| POST | /api/v1/tasks/{id}/links | `tasks.manage` | `{ type, targetTaskId }` | 201 link | TASK_LINK_SELF, TASK_LINK_DUPLICATE, TASK_LINK_CYCLE, RESOURCE_NOT_FOUND |
| DELETE | /api/v1/tasks/{id}/links/{linkId} | `tasks.manage` | none | 204 | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S93 | Given a parent, when adding a sub-task, then it is created in the parent's project with the parent reference | Integration |
| TSK-S94 | Given a sub-task, when adding a sub-task under it, then TASK_SUBTASK_DEPTH_EXCEEDED | Unit |
| TSK-S95 | Given a parent with 50 children, when adding the 51st, then TASK_SUBTASK_LIMIT; 49 -> 50th succeeds | Unit |
| TSK-S96 | Given a COMPLETED parent, when adding a sub-task, then TASK_READ_ONLY_STATUS | Unit |
| TSK-S97 | Given children with logs 2 h and 5.5 h and parent 1 h, when reading the parent, then actual 8.5 and estimate = children sum | Unit |
| TSK-S98 | Given a child's estimate edited, when reading the parent, then the roll-up reflects it without a stored value | Integration |
| TSK-S99 | Given the project overview, when a parent has children, then the parent's own estimate is not double counted | Integration |
| TSK-S100 | Given A blocks B, when adding B blocks A, then TASK_LINK_CYCLE; also for A->B->C->A | Unit |
| TSK-S101 | Given a link to itself, when adding, then TASK_LINK_SELF | Unit |
| TSK-S102 | Given RELATES_TO A-B, when adding RELATES_TO B-A, then TASK_LINK_DUPLICATE | Unit |
| TSK-S103 | Given a target in a project the caller cannot see, when adding the link, then 404 | Integration |
| TSK-S104 | Given a cross-project link visible to someone without access to the target, when they view it, then "Restricted task" with no title | Integration |
| TSK-S105 | Given B is blocked by an open A, when completing B, then TASK_BLOCKED_BY_LINKED_TASK; after A completes it succeeds | Integration |
| TSK-S106 | Given a user without tasks.manage, when adding a link, then 403 | Integration |
| TSK-S107 | Given the Add link dialog, when picking type and task, then the new row appears with direction wording correct on both tasks | Component |
| TSK-S108 | Given removing a link, when deleted, then audit TASK_LINK_REMOVED and both tasks no longer show it | Integration |

---

## TSK-07 Task detail: logs, blockers, history, estimate vs actual

**1. Purpose.** The single page for everything about one task.

**2. Actors and permissions.** `tasks.view` (scoped). Log tab entries follow `worklogs.view` scope; blockers tab needs `blockers.view`. Actions on the page are gated by their own permissions (`tasks.manage`, `tasks.assign`, `tasks.transition`, `blockers.raise`, `worklogs.create`).

**3. Wireframe** (route `/tasks/{id}` or `/tasks/BILL-14`)

```text
+--------------------------------------------------------------------------------------+
| Breadcrumb: Projects > Billing Revamp > BILL-14                                      |
| [PageHeader] BILL-14  Fix invoice rounding        [StatusBadge IN_PROGRESS v]        |
|  actions (gated): [Edit] [Assign] [Log time] [Raise blocker] [ ... more ]            |
+------------------------------------------+-------------------------------------------+
| Description (markdown)                   | Details                                   |
| ...                                      |  Project   Billing Revamp                 |
|                                          |  Assignee  Asha Verma     Priority HIGH   |
| Estimate vs actual                       |  Category  Bug fixing     Due 2026-12-30  |
|  Est 6 h [=========]                     |  Created   2026-12-10 by R. Rao           |
|  Act 9.5 h [==============] 158% (!)     |  Parent    -     Source: MANUAL           |
|  Remaining: none (overrun +3.5 h)        |  Flags     (!) Overrun                    |
+------------------------------------------+-------------------------------------------+
| Tabs: [Work logs] [Blockers (1)] [History] [Sub-tasks and links] [Comments (P3)]     |
| Work logs: Date | Who | Category | Minutes | Note          (scope-limited; totals all) |
| Blockers: Severity | Type | Raised | Age | Owner | Status                              |
| History: see TSK-05                                                                  |
+--------------------------------------------------------------------------------------+
States: 404 page (not found or out of scope); [ConflictBanner] "Task updated by Dev P."
```

**4. Flow**

```mermaid
flowchart TD
  A["Open task by id or key"] --> B["GET /tasks/{idOrKey}"]
  B --> C{"Found in scope?"}
  C -- no --> C1["404 page"]
  C -- "moved key alias" --> C2["Redirect to current key"]
  C -- yes --> D["Render header, details, estimate vs actual"]
  D --> E["Tab opened: lazy load tab data"]
  E --> F{"Tab permission and scope"}
  F -- "no blockers.view" --> F1["Hide blockers tab"]
  F -- ok --> G["GET tab endpoint, paging"]
  G --> H{"Error?"}
  H -- yes --> H1["Tab-level ErrorState with retry"]
  H -- no --> I["Render"]
```

**5. Business rules and validations**
1. `GET /tasks/{idOrKey}` accepts the GUID or the key; an old key (after project move) resolves through the alias and the response includes `canonicalKey` so the UI redirects.
2. **Actual hours** = sum of non-deleted log minutes on the task (and sub-tasks for parents) / 60, 2 decimals, from all contributors, regardless of the caller's log visibility. **Remaining** = max(estimate - actual, 0) when an estimate exists.
3. Overrun (strict > 120%) displays the flag and percentage; no estimate displays "No estimate" and hides the bar.
4. The work-log tab lists only rows the caller may see under `worklogs.view` (self for developer, team for manager, all for admin/reviewer); a footer states "Total includes time by others".
5. The blockers tab needs `blockers.view`; open blockers first, then resolved, with ageing in working days.
6. The history tab is the TSK-05 history merged with assignee, estimate, priority and due-date changes (field-level), newest first, paged 25.
7. Action buttons use `PermissionGate` plus the task's `allowedActions` from the DTO (so state-dependent hiding, such as no Edit on COMPLETED, is server driven).
8. Description is Markdown rendered through a sanitiser (no raw HTML, links get `rel="noopener noreferrer"`).
9. The page polls the ETag (`HEAD`) or refetches on focus; a changed ETag shows the conflict banner rather than silently replacing edit state.
10. Soft-deleted tasks do not exist in the UI; deleted-log hours are excluded from totals.
11. Data returned never includes hours or notes for logs outside the caller's scope.

**6. UI states.** Loading skeleton per section; per-tab loading, empty ("No logs yet", "No blockers", "No history beyond creation"), error; forbidden on tabs (hidden); 404 page; stale banner.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/tasks/{idOrKey} | `tasks.view` | none | task + `actualHours`, `remainingHours`, `flags[]`, `allowedActions[]`, `canonicalKey` + ETag | RESOURCE_NOT_FOUND |
| GET | /api/v1/tasks/{id}/logs | `tasks.view` and `worklogs.view` | paging | paged logs within scope + `totalMinutesAllContributors` | PERMISSION_DENIED |
| GET | /api/v1/tasks/{id}/blockers | `blockers.view` | paging | paged blockers | PERMISSION_DENIED |
| GET | /api/v1/tasks/{id}/history | `tasks.view` | paging | merged history | RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S109 | Given a task visible to the caller, when fetching by GUID or by key, then the same task returns | Integration |
| TSK-S110 | Given a task moved to another project, when opening the old key, then it resolves and the UI redirects to the new key | Integration |
| TSK-S111 | Given a task outside scope, when fetching, then 404 and the same 404 page as an unknown key | Integration |
| TSK-S112 | Given logs by two people, when a developer opens the task, then the total includes both but the log list shows only their own with the footer note | Integration |
| TSK-S113 | Given a manager, when opening, then logs of team members show; of non-team members do not | Integration |
| TSK-S114 | Given 9.5 h actual vs 6 h estimate, when rendering, then 158% with the overrun flag and remaining 0 | Unit |
| TSK-S115 | Given no estimate, when rendering, then "No estimate" and no progress bar or percentage | Component |
| TSK-S116 | Given a soft-deleted log, when totals compute, then it is excluded | Integration |
| TSK-S117 | Given a user without blockers.view, when opening, then the Blockers tab is hidden and the endpoint returns 403 | Integration |
| TSK-S118 | Given a COMPLETED task, when rendered, then Edit and Assign are not offered (allowedActions) while Reopen is | Component |
| TSK-S119 | Given changes to assignee, estimate and priority, when opening History, then field-level rows show old and new values with actor | Integration |
| TSK-S120 | Given the task changed elsewhere, when the page regains focus, then the ConflictBanner appears and unsaved edits are not overwritten | Component |
| TSK-S121 | Given a failing Logs tab request, when rendered, then only that tab shows ErrorState with retry | Component |
| TSK-S122 | Given a parent task, when rendering actual hours, then children's logs are included | Unit |
| TSK-S123 | Given malicious markdown in the description, when rendered, then scripts and raw HTML are not executed | Component |
| TSK-S124 | Given a reviewer, when opening a task, then all read data shows and no action buttons appear | Component |

---

## TSK-08 Quick-create a task from the log screen

**1. Purpose.** Let a developer log work for something that has no task yet (for example a production support issue) in seconds, without leaving the log flow.

**2. Actors and permissions.** `tasks.manage` (developer or manager, projects they belong to). The log itself needs `worklogs.create` (LOG-01).

**3. Wireframe** (inline panel inside the My Day "Add log" form, route `/logs`)

```text
+--------------------------------------------------------------------------------------+
| Add log                                                                              |
| Task [ Search tasks...                            v ]   (+ Create a new task)        |
|   dropdown footer: [ + Create task "Prod: invoice timeout" ]                         |
| Quick task [Inline panel, opened by that action]                                     |
|   Project *  [ Billing Revamp v ] (my projects accepting tasks; last used preselected)|
|   Title *    [ Prod: invoice timeout ____________ ] (3-200)                          |
|   Category * [ Support v ]   Priority [ Medium v ]   Estimate (h) [ optional ]       |
|   Assigned to: you      Status: To do      Marked "Needs triage" for your manager    |
|                                              [Cancel]  [Create and select]           |
| After create: the new task is selected in the log form; the log is NOT saved yet.    |
+--------------------------------------------------------------------------------------+
Errors inline: "You are not a member of any project that accepts tasks." (EmptyState)
```

**4. Flow**

```mermaid
flowchart TD
  A["On log form, user cannot find the task"] --> B["Open quick-create panel"]
  B --> C["Fill project, title, category"]
  C --> D{"Client validation?"}
  D -- no --> D1["Inline errors"]
  D -- yes --> E["POST /tasks/quick with Idempotency-Key"]
  E --> F{"Server checks"}
  F -- "rate limit" --> F1["429 RATE_LIMITED"]
  F -- "not member / project not accepting" --> F2["404 / 409 PRJ_NOT_ACCEPTING_WORK"]
  F -- "category invalid" --> F3["400 TASK_CATEGORY_INVALID"]
  F -- ok --> G["Task created, assignee self, source QUICK_CREATE"]
  G --> H["Select it in the log form, user completes and saves the log"]
  H --> I["Manager sees Needs triage chip in task list"]
```

**5. Business rules and validations**
1. Fields: `projectId` (required), `title` (required 3-200), `categoryId` (required, active), `priority` (default MEDIUM), `estimateHours` (optional, 0.25-1000). No assignee input: assignee is always the caller; no due date, no description, no parent.
2. The caller must be a current member of the project and the project must accept tasks (`PRJ_NOT_ACCEPTING_WORK`). Projects offered are only those satisfying both.
3. Created with status `TODO`, `source=QUICK_CREATE`, flag `NEEDS_TRIAGE` until a manager edits the task or dismisses the flag (TSK-03 edit by someone with team scope clears it). The LOG module decides any auto-start to IN_PROGRESS through TSK-05; this feature does not.
4. Rate limit 30 quick-creates per user per hour (`RATE_LIMITED`); `Idempotency-Key` prevents double tasks on retry/double click.
5. A duplicate-title warning (TSK-03 rule 8) is returned but does not block.
6. The new task writes the same history and audit rows as TSK-03 (`TASK_CREATED` with `source`), and notifies the project owner once per task.
7. The log form is unaffected if creation fails; typed log data is preserved.
8. Remembers the last used project and category per user (client preference, not stored on the server).
9. The panel reuses `[TaskForm]` fields in compact mode (same validators), not a second implementation.

**6. UI states.** Loading projects; empty (no eligible project) with guidance; submitting; error banner; rate-limited message with retry time; forbidden: the "Create a new task" action is hidden without `tasks.manage`.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/tasks/quick | `tasks.manage` | `{ projectId, title, categoryId, priority?, estimateHours? }`, `Idempotency-Key` | 201 task `{ id, key, title, status, source }` + `warnings[]` | VALIDATION_FAILED, TASK_CATEGORY_INVALID, PRJ_NOT_ACCEPTING_WORK, RATE_LIMITED, RESOURCE_NOT_FOUND |
| GET | /api/v1/projects/eligible-for-quick-task | `tasks.manage` | none | projects where caller is a member and tasks are accepted | PERMISSION_DENIED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S125 | Given a member of an ACTIVE project, when quick-creating, then 201, assignee is the caller, status TODO, source QUICK_CREATE, NEEDS_TRIAGE flag set | Integration |
| TSK-S126 | Given the caller is not a member, when posting for that project, then 404 | Integration |
| TSK-S127 | Given an ON_HOLD, COMPLETED or ARCHIVED project, when posting, then PRJ_NOT_ACCEPTING_WORK and the picker omits it | Integration |
| TSK-S128 | Given a body with assigneeId, when posting, then VALIDATION_FAILED (field not accepted) | Integration |
| TSK-S129 | Given an inactive category, when posting, then TASK_CATEGORY_INVALID | Integration |
| TSK-S130 | Given title of 2, 3, 200, 201 chars, when posting, then 3 and 200 pass | Unit |
| TSK-S131 | Given 30 quick-creates in an hour, when the 31st is posted, then 429 RATE_LIMITED | Integration |
| TSK-S132 | Given a double click or retry with the same Idempotency-Key, when posted, then one task | Integration |
| TSK-S133 | Given a manager with team scope edits the quick task, when saved, then NEEDS_TRIAGE clears | Integration |
| TSK-S134 | Given a task is created, when the log form continues, then the new task is selected and no work log has been created automatically | Component |
| TSK-S135 | Given the request fails, when shown, then an inline error appears and the log form's typed values remain | Component |
| TSK-S136 | Given a user without tasks.manage, when opening the log form, then the "Create a new task" action is absent | Component |
| TSK-S137 | Given no eligible project, when opening the panel, then the EmptyState explains and offers no form | Component |
| TSK-S138 | Given a successful create, when the owner checks notifications, then one notification exists for that task | Integration |
| TSK-S139 | Given the compact panel and the full form, when validating, then both use the same validator (shared schema test) | Unit |

---

## TSK-09 Task comments (P3)

**1. Purpose.** Discuss a task in context without leaving the tool.

**2. Actors and permissions.** Read: `tasks.view`. Write, edit, delete own: `tasks.manage` (developer and manager roles in the catalog; there is no dedicated comments permission, see the assumptions list). Delete others' comments: manager with team scope via `tasks.manage`.

**3. Wireframe** (task detail tab "Comments")

```text
+--------------------------------------------------------------------------------------+
| Comments (4)                                                       [Newest first v]  |
| +----------------------------------------------------------------------------------+ |
| | (avatar) Ravi Rao   2026-12-18 10:05            [Edit] [Delete]  (own or manager)| |
| | Please check the half-up rounding case first.                                    | |
| | (edited 10:09)                                                                   | |
| +----------------------------------------------------------------------------------+ |
| | (avatar) Asha Verma 2026-12-18 11:20                                             | |
| | Found it, fix in review.                                                         | |
| +----------------------------------------------------------------------------------+ |
| [PermissionGate tasks.manage]                                                        |
| [ Write a comment... (markdown)                                     ] 0/2000         |
|                                                          [ Post comment ]            |
+--------------------------------------------------------------------------------------+
Deleted comment placeholder (visible to managers only as "Comment removed by ..."):
Empty: [EmptyState] "No comments yet"        Reviewer view: list only, no composer.
```

**4. Flow**

```mermaid
flowchart TD
  A["Open Comments tab"] --> B["GET /tasks/{id}/comments"]
  B --> C["User writes and posts"]
  C --> D{"Body 1-2000 chars after trim?"}
  D -- no --> D1["Inline error, no request"]
  D -- yes --> E["POST /tasks/{id}/comments"]
  E --> F{"Task visible, caller may comment, task not CANCELLED older than 30 days?"}
  F -- no --> F1["403 / 404 / 409 TASK_COMMENTS_CLOSED"]
  F -- ok --> G["Saved, sanitised, notify assignee and participants"]
  H["Edit or delete"] --> I{"Own comment within 15 minutes (edit) or own/manager (delete)?"}
  I -- no --> I1["403 / 409 TASK_COMMENT_EDIT_WINDOW_CLOSED"]
  I -- yes --> J["Update with edited marker / soft delete"]
```

**5. Business rules and validations**
1. `body` 1-2000 chars after trim, Markdown, sanitised on output; empty or whitespace -> `VALIDATION_FAILED`.
2. Authors may edit their own comment within 15 minutes of creation (`TASK_COMMENT_EDIT_WINDOW_CLOSED` after); edits show "(edited)" and keep the original in `CommentRevision` for audit.
3. Delete is soft: authors may delete their own at any time; a manager with team scope may delete comments on tasks in their scope; the placeholder shows who removed it (managers only see the original text in audit).
4. Comments are allowed on any status except CANCELLED tasks older than 30 days or projects ARCHIVED (`TASK_COMMENTS_CLOSED`).
5. Notifications go to the assignee and prior commenters (max 20 recipients), never to the author, deduplicated, one per comment; `@mention` is out of scope.
6. Rate limit 30 comments/min/user (`RATE_LIMITED`).
7. Paging 25 per page, newest first by default; deterministic ordering by `createdAtUtc, id`.
8. Visibility follows task visibility; reviewers and admins can read but have no `tasks.manage`, so no composer.
9. Audit `TASK_COMMENT_ADDED`, `TASK_COMMENT_EDITED`, `TASK_COMMENT_DELETED` (body in the audit new/old values).
10. Edits and deletes need `If-Match` on the comment row version.

**6. UI states.** Loading skeleton; empty; error with retry; composer disabled while posting; conflict on edit; forbidden composer hidden; closed-comments banner.

**7. API**

| Method | Path | Permission | Request summary | Response summary | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/tasks/{id}/comments | `tasks.view` | `page, sort` | paged comments | RESOURCE_NOT_FOUND |
| POST | /api/v1/tasks/{id}/comments | `tasks.manage` | `{ body }` | 201 comment | VALIDATION_FAILED, TASK_COMMENTS_CLOSED, RATE_LIMITED |
| PUT | /api/v1/tasks/{id}/comments/{commentId} | `tasks.manage` | `{ body }`, `If-Match` | 200 | TASK_COMMENT_EDIT_WINDOW_CLOSED, PERMISSION_DENIED, CONCURRENCY_CONFLICT |
| DELETE | /api/v1/tasks/{id}/comments/{commentId} | `tasks.manage` | none | 204 | PERMISSION_DENIED, RESOURCE_NOT_FOUND |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TSK-S140 | Given a visible task, when a developer posts a valid comment, then 201, sanitised body, assignee notified, audit entry exists | Integration |
| TSK-S141 | Given body of 0 (after trim), 1, 2000, 2001 chars, when posting, then VALIDATION_FAILED, ok, ok, VALIDATION_FAILED | Unit |
| TSK-S142 | Given a comment 14:59 old and 15:01 old, when editing, then allowed and TASK_COMMENT_EDIT_WINDOW_CLOSED respectively | Unit |
| TSK-S143 | Given an edit, when saved, then "(edited)" shows and the original is kept in revisions | Integration |
| TSK-S144 | Given another user's comment, when a developer edits or deletes it, then 403 | Integration |
| TSK-S145 | Given a manager in team scope, when deleting a team member's comment, then it is soft deleted and shows the removed placeholder | Integration |
| TSK-S146 | Given a manager outside the team scope of the task, when deleting, then 403/404 | Integration |
| TSK-S147 | Given a CANCELLED task older than 30 days or an ARCHIVED project, when posting, then TASK_COMMENTS_CLOSED | Unit |
| TSK-S148 | Given a reviewer or admin, when viewing, then the list shows and no composer; POST returns 403 | Integration |
| TSK-S149 | Given 31 comments in a minute, when the 31st posts, then RATE_LIMITED | Integration |
| TSK-S150 | Given a script tag in the body, when rendered, then it is neutralised | Component |
| TSK-S151 | Given the author is also assignee, when posting, then they receive no notification | Unit |
| TSK-S152 | Given two edits racing, when the second uses a stale ETag, then CONCURRENCY_CONFLICT | Integration |
| TSK-S153 | Given 60 comments, when paging, then order is stable with no duplicates across pages | Integration |
| TSK-S154 | Given a task out of scope, when GET comments, then 404 | Integration |
