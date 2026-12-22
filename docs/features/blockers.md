# BLK: Blockers (BLK-01 .. BLK-05)

Conventions (ProblemDetails, warning acknowledgement, `rowVersion` concurrency, dates, shared components) are in `work-logs.md` section 0. Scenario IDs `BLK-Snn` are the contract for the test suite.

## 0. Module model

- **Blocker**: `id, title (3..150), description (<= 2000), typeId (references a CFG-06 blocker type, for example Dependency, Environment or Access; created by an administrator), severity (LOW | MEDIUM | HIGH | CRITICAL), status (OPEN | RESOLVED | CANCELLED), raisedBy, raisedAt (UTC), owner (exactly one of ownerEmployeeId | ownerTeamId | ownerExternalName), followUpDate?, dependencyTaskId?, escalatedAt?, escalatedToId?, resolvedAt?, resolvedBy?, resolutionNote?, resolutionSource (USER | SYSTEM_DEPENDENCY | SYSTEM_TASK_CANCELLED), rowVersion`.
- **BlockerTask** (junction, from day one): `blockerId, taskId, statusBeforeBlock, linkedAt, unlinkedAt?`. P1 screens create one link; BLK-05 exposes many.
- Enums: `BlockerSeverity`, `BlockerStatus` (the blocker type is data, CFG-06; escalation never depends on it). Escalation is a flag plus an `BlockerEscalation` row, not a status, so "open and escalated" is queryable.
- Task side: a task is `BLOCKED` while at least one open blocker links to it. `statusBeforeBlock` stores the status the task had immediately before it became BLOCKED (only set by the first blocker).
- Settings: `blockers.escalationWorkingDays` [2] (CFG-03). Age is measured in **working days of the raiser's office calendar** (LVE-05 week-offs and holidays), independent of anyone's personal leave.
- Ownership meaning for permissions: "own" = raised by me, or I am the owner employee; "team" = blockers on tasks of my team members or raised by them; "scoped" for viewing = own, assigned to me, tasks in my projects.
- Task status transitions in and out of BLOCKED are performed through the TSK-05 service (history rows written), never by direct update.

---

## BLK-01: Raise blocker (type, severity, owner)

**Purpose.** Let a developer record that a task cannot proceed, who can unblock it, and notify the manager immediately.

**Actors and permissions.** `blockers.raise` (DEV, MGR), scope self (task assignee or project member). Viewing the result needs `blockers.view`.

**Wireframe: Raise blocker dialog (from Task detail, Blocker list, and My Day)**

```text
+------------------------------ [ConfirmDialog] Raise blocker --------------------------+
| Task*       [ PRJ-12 Fix invoice rounding v ]  (current status: IN_PROGRESS)            |
| Title*      [FormField........................................] (3-150)               |
| Type*       [ACCESS v]     Severity* [HIGH v]                                          |
| Owner*      ( ) Employee [search]  ( ) Team [v]  ( ) External [name]                    |
| Follow-up date [DatePicker]  (shown for THIRD_PARTY, required)                          |
| Depends on task [search] (shown for DEPENDENCY)                                         |
| Description [......................................................] 0/2000            |
| Info: "Task will move to BLOCKED. Your manager will be notified."   [Cancel] [Raise]    |
+-----------------------------------------------------------------------------------------+
```

**Flow**

```mermaid
flowchart TD
  A[Submit] --> B{Fields valid, owner exactly one}
  B -- no --> E1[422 field codes]
  B -- yes --> C{Caller is assignee or member, task status open?}
  C -- no --> E2[403 BLOCKER_TASK_NOT_ACCESSIBLE / 422 BLOCKER_TASK_CLOSED]
  C -- yes --> D[Tx with task row lock]
  D --> F[Insert blocker and link]
  F --> G{Task already BLOCKED?}
  G -- no --> H[Save statusBeforeBlock, transition task to BLOCKED via TSK-05]
  G -- yes --> I[Keep existing statusBeforeBlock]
  H --> J[Audit, outbox: notify manager and owner]
  I --> J
  J --> K[201]
```

**Business rules and validations**
1. `title` 3..150 (`BLOCKER_TITLE_INVALID`); `description` <= 2000; type and severity valid enum values (`BLOCKER_TYPE_INVALID`, `BLOCKER_SEVERITY_INVALID`).
2. Owner exactly one of employee (active), team (active) or external name 2..100 (`BLOCKER_OWNER_INVALID`). Owner employee cannot be the raiser for type other than PERSONAL (`BLOCKER_OWNER_SELF`).
3. `THIRD_PARTY` requires `followUpDate` >= today (`BLOCKER_FOLLOWUP_REQUIRED`); other types ignore it.
4. `DEPENDENCY` accepts `dependencyTaskId` (optional but needed for auto-resolve, BLK-05); it must differ from the blocked task (`BLOCKER_DEPENDENCY_INVALID`) and must not create a cycle (A blocked by B while B blocked by A: `BLOCKER_DEPENDENCY_CYCLE`).
5. Caller must be assignee or project member of the task (`BLOCKER_TASK_NOT_ACCESSIBLE`, 403). Task in COMPLETED or CANCELLED: `BLOCKER_TASK_CLOSED`. Task in TODO, IN_PROGRESS, IN_REVIEW or already BLOCKED is allowed.
6. Raising on a non-BLOCKED task saves `statusBeforeBlock` and moves the task to BLOCKED. A second blocker on a BLOCKED task keeps the original `statusBeforeBlock`.
7. Duplicate guard: an OPEN blocker on the same task with the same type and the same title (case-insensitive) is a warning `BLOCKER_DUPLICATE_SUSPECTED` (ackable).
8. Manager (reporting manager of the assignee, or project owner if none) and the owner employee are notified through the outbox after commit. CRITICAL severity also goes to the project owner.
9. Everything runs in one transaction with a row lock on the task, so two concurrent raises produce one transition to BLOCKED and one saved `statusBeforeBlock`.
10. `raisedAt` is the server UTC instant; client time is ignored.
11. Raise is audited (blocker and the task status change).

**UI states.** Loading task picker; Empty n/a; Error: field errors and banner; Forbidden: Raise button hidden for roles without `blockers.raise` (ADM, REV); Stale: task closed since page load gives `BLOCKER_TASK_CLOSED` and refresh.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/tasks/{taskId}/blockers | blockers.raise | title, type, severity, owner, followUpDate, dependencyTaskId, description, acks | 201 blocker + task status | `BLOCKER_TITLE_INVALID`, `BLOCKER_OWNER_INVALID`, `BLOCKER_OWNER_SELF`, `BLOCKER_FOLLOWUP_REQUIRED`, `BLOCKER_DEPENDENCY_INVALID`, `BLOCKER_DEPENDENCY_CYCLE`, `BLOCKER_TASK_NOT_ACCESSIBLE`, `BLOCKER_TASK_CLOSED`, `WARNINGS_REQUIRE_ACK` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| BLK-S01 | Given an IN_PROGRESS task, when raising, then 201, task BLOCKED, statusBeforeBlock IN_PROGRESS, history row, manager notified | Integration |
| BLK-S02 | Given a task already BLOCKED by blocker 1, when raising blocker 2, then statusBeforeBlock stays the original and no second status transition occurs | Integration |
| BLK-S03 | Given a TODO or IN_REVIEW task, then statusBeforeBlock records that status | Unit |
| BLK-S04 | Given COMPLETED or CANCELLED task, then 422 BLOCKER_TASK_CLOSED | Integration |
| BLK-S05 | Given a user who is neither assignee nor member, then 403 BLOCKER_TASK_NOT_ACCESSIBLE | Integration |
| BLK-S06 | Given ADM or REV, then 403 FORBIDDEN | Integration |
| BLK-S07 | Given owner missing or two owner kinds supplied, then 422 BLOCKER_OWNER_INVALID | Unit |
| BLK-S08 | Given THIRD_PARTY without follow-up date or a past date, then 422 BLOCKER_FOLLOWUP_REQUIRED | Unit |
| BLK-S09 | Given a dependency task equal to the blocked task, then 422 BLOCKER_DEPENDENCY_INVALID; A blocked by B while B is blocked by A gives BLOCKER_DEPENDENCY_CYCLE | Unit |
| BLK-S10 | Given an identical open blocker (same type and title), then 409 warning, acked then 201 | Unit |
| BLK-S11 | Given two concurrent raises on one task, then both succeed, task is BLOCKED once, statusBeforeBlock is not overwritten | Integration |
| BLK-S12 | Given severity CRITICAL, then the project owner is notified in addition to the manager | Integration |
| BLK-S13 | Given any raise, then audit has blocker creation and the task status change with the actor | Integration |
| BLK-S14 | Given a task with no reporting manager, then the project owner is notified and no error occurs | Integration |
| BLK-S15 | Given the dialog, when type becomes THIRD_PARTY then follow-up appears as required, and DEPENDENCY shows the dependency picker | Component |
| BLK-S16 | Given a developer raises a blocker from the task page and sees the task flip to BLOCKED and the blocker in the list | E2E |

---

## BLK-02: Blocker list and board with ageing

**Purpose.** Give developers, managers and reviewers a scoped view of open and resolved blockers with age, severity and escalation state.

**Actors and permissions.** `blockers.view`: DEV scoped (raised by me, owned by me, tasks assigned to me or in my projects), MGR team, ADM and REV all.

**Wireframe: Blockers (`/blockers`)**

```text
| [PageHeader] Blockers        [List | Board]                          [+ Raise blocker]   |
| Filters: Status [Open v] Severity [All v] Type [All v] Project [v] Owner [v] [x] Escalated |
| [DataTable] (list)                                                                         |
| Title            | Task / Project   | Type   | Sev      | Owner   | Raised by | Age(wd) | State      |
| No VPN access    | PRJ-12 / Billing | ACCESS | [HIGH]   | IT Team | A. Rao    | 3       | [Escalated]|
| Wait vendor API  | PRJ-20 / Portal  | 3RDPTY | [MEDIUM] | Vendor X| B. Nair   | 1 (f/u 18 Dec)| [Open]|
| Pagination [<] 1 2 [>]   Sort: Age desc | Severity | Raised                              |
| Board:  | Open (<N wd) | Ageing (N-1..) | Escalated | Resolved (7d) |  cards: title, task, sev dot, age |
| Age colour: green 0-1 wd, amber approaching threshold, red escalated   [EmptyState] "No blockers"|
```

**Flow**

```mermaid
flowchart TD
  A[Open /blockers] --> B[GET blockers with filters, scope applied server-side]
  B --> C{Result}
  C -- forbidden --> F[403 page]
  C -- empty --> G[EmptyState]
  C -- items --> H[Render list or board]
  H --> I[Row action: open task, Resolve BLK-04, Raise BLK-01]
```

**Business rules and validations**
1. Scope is applied in the query filter, never in the UI. A request for an `employeeId`, `projectId` outside scope returns empty or `FORBIDDEN` (explicit employee filter out of scope = 403).
2. Age = working days between the raised local date (raiser's office) and today in that zone: the raise day is day 0, each later working day adds 1 (Fri raise, Mon = 1). Resolved blockers show duration in working days between raised and resolved dates. Age is computed with LVE-05 calendar data in bulk.
3. Board columns: `Open` (age < threshold - 1), `Ageing` (age = threshold - 1, i.e. about to escalate), `Escalated` (escalatedAt set), `Resolved` (last 7 days). A blocker is in exactly one column.
4. Filters: status (OPEN, RESOLVED, CANCELLED, ALL), severity, type, project, owner, escalated, raised date range (max 366 days), search by title. Paging default 20, max 100. Sort whitelist: age, severity, raisedAt, title (`SORT_FIELD_INVALID` otherwise).
5. Severity ordering CRITICAL > HIGH > MEDIUM > LOW is by enum rank, not alphabet.
6. Soft-deleted tasks hide their blockers (cancelled-with-task blockers stay visible with status CANCELLED).
7. Responses never include description of blockers outside scope.
8. Employee-leave days do not stop ageing (rule from module model).

**UI states.** Loading skeleton cards; Empty `[EmptyState]` ("No open blockers. Great"); Error with retry; Forbidden 403 page if no `blockers.view`; Stale: list auto-refreshes on window focus and after resolve or raise.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/blockers?status=&severity=&type=&projectId=&ownerId=&escalated=&from=&to=&q=&sort=&page= | blockers.view | filters | paged blockers with age | `SORT_FIELD_INVALID`, `RANGE_TOO_LARGE`, `FORBIDDEN` |
| GET | /api/v1/blockers/{id} | blockers.view | none | blocker with tasks, escalations | `BLOCKER_NOT_FOUND` |
| GET | /api/v1/blockers/board | blockers.view | filters | columns with counts | `FORBIDDEN` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| BLK-S17 | Given a developer, then only blockers they raised, own, or on their tasks and projects are returned | Integration |
| BLK-S18 | Given a manager, then team blockers are returned and other teams' are not | Integration |
| BLK-S19 | Given ADM or REV, then all blockers are returned | Integration |
| BLK-S20 | Given a request for an out-of-scope employeeId, then 403 | Integration |
| BLK-S21 | Given raise on Friday 16:00, then Monday age is 1 and Tuesday age is 2 (weekend not counted) | Unit |
| BLK-S22 | Given a holiday on Monday, then Tuesday age is 1 | Unit |
| BLK-S23 | Given the raiser on leave for 3 days, then age still advances on working days | Unit |
| BLK-S24 | Given threshold 2, then board columns: age 0 Open, age 1 Ageing, escalated in Escalated, resolved in last 7 days in Resolved, each exactly once | Unit |
| BLK-S25 | Given sort=severity desc, then CRITICAL first; unknown sort gives 422 SORT_FIELD_INVALID | Unit |
| BLK-S26 | Given 250 blockers, then paging returns stable ordering with correct totals | Integration |
| BLK-S27 | Given a cancelled task, then its blockers show status CANCELLED | Integration |
| BLK-S28 | Given Reviewer role, then Raise and Resolve actions are absent (PermissionGate) | Component |
| BLK-S29 | Given no results, then EmptyState; given API error, then retry banner | Component |
| BLK-S30 | Given the board, when switching to list, then filters persist in the URL | Component |

---

## BLK-03: Auto-escalation of aged blockers (background job, X backend)

**Purpose.** Make sure blockers that stay open too long reach a manager without anyone remembering to chase.

**Actors and permissions.** System job `BlockerEscalationJob`. The resulting notification is visible to the recipient under `notifications.view`.

**Sequence diagram (no screen)**

```mermaid
sequenceDiagram
  participant SCH as Scheduler (hourly)
  participant LK as Distributed lock
  participant JOB as BlockerEscalationJob
  participant CAL as ExpectedHoursCalculator (calendar)
  participant DB as Blockers and escalations
  participant OB as Outbox
  SCH->>LK: acquire "blocker-escalation" (TTL 10 min)
  alt lock held elsewhere
    LK-->>SCH: skip run
  else acquired
    JOB->>DB: load OPEN, not escalated blockers in batches of 200
    loop each blocker
      JOB->>CAL: working days between raised local date and now (raiser office zone)
      alt age >= escalationWorkingDays and local time >= 09:00
        JOB->>DB: insert BlockerEscalation (unique blockerId+level 1), set escalatedAt
        JOB->>OB: notify escalation target (in-app + email), audit actor SYSTEM
      else
        JOB->>JOB: skip
      end
    end
    JOB->>LK: release
  end
```

**Business rules and validations**
1. Candidates: status OPEN, `escalatedAt` null, linked task not CANCELLED. Job runs hourly and evaluates each blocker in the raiser's office time zone.
2. Threshold: `age >= blockers.escalationWorkingDays` (default 2) where age uses the working-day definition of BLK-02 rule 2. Evaluation happens on a working day only, at or after 09:00 local time (so an escalation never fires at midnight or on a holiday). Example: raised Fri 16:00, threshold 2: Mon age 1, Tue age 2, escalated Tue 09:00 local.
3. Escalation target: the reporting manager of the task assignee; if none, the project owner; if none, the raiser's reporting manager; if still none, the blocker is marked `escalationTargetMissing` and an admin-visible audit warning is written (no silent loss).
4. Idempotent: unique `(blockerId, level)` on `BlockerEscalation`; re-runs, retries and two nodes can never escalate twice or send two notifications (notification dedupe key = escalation id).
5. Resolved or cancelled blockers are never escalated, even if resolved while the job runs (re-checked under row lock before writing).
6. Catch-up: after downtime the next run escalates everything that is due (no missed window); an old blocker is escalated once, not once per missed day.
7. Setting change (e.g. 2 to 3) applies at the next run; already escalated blockers stay escalated; raising the threshold never un-escalates.
8. Escalation does not change blocker status or task status; it sets `escalatedAt`, `escalatedToId`, appears in the Escalated board column and the manager dashboard.
9. Batch failure isolation: an exception on one blocker is logged with its id and does not stop the batch; the job reports counts (evaluated, escalated, failed) to structured logs with the correlation id.
10. Escalation is audited with actor SYSTEM.

**UI states.** No screen. Effects: red Escalated badge (BLK-02), notification to manager, manager dashboard counter.

**API (internal and admin read)**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| job | `BlockerEscalationJob.RunAsync()` | system | none | counts | none (failures logged) |
| GET | /api/v1/blockers/{id}/escalations | blockers.view | none | escalation rows | `BLOCKER_NOT_FOUND` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| BLK-S31 | Given an open blocker with age 2 and threshold 2 at 09:05 local on a working day, then escalated to the assignee's manager and one notification queued | Integration |
| BLK-S32 | Given age 1, then not escalated | Unit |
| BLK-S33 | Given raised Friday 16:00, then Saturday and Sunday runs do nothing, Monday not yet, Tuesday 09:00 escalates | Unit |
| BLK-S34 | Given the job runs twice or concurrently on two nodes, then exactly one escalation row and one notification | Integration |
| BLK-S35 | Given a blocker resolved between selection and write, then no escalation is written | Integration |
| BLK-S36 | Given a holiday between raise and now, then the holiday day does not count toward age | Unit |
| BLK-S37 | Given the assignee has no manager, then the project owner is the target; given neither, then escalationTargetMissing and an audit warning | Unit |
| BLK-S38 | Given job downtime for 5 days, then after restart each due blocker is escalated once | Integration |
| BLK-S39 | Given the raiser in Tokyo and the job server in UTC, then evaluation uses Tokyo's date and 09:00 local | Unit |
| BLK-S40 | Given threshold changed from 2 to 3, then escalated blockers stay escalated and new evaluations use 3 | Integration |
| BLK-S41 | Given one blocker throws during processing, then others still escalate and counts report one failure | Integration |
| BLK-S42 | Given the escalation, then audit row actor SYSTEM and escalatedAt set; status of blocker and task unchanged | Integration |
| BLK-S43 | Given a CANCELLED task, then its blockers are skipped | Unit |

---

## BLK-04: Resolve blocker with note; restore task status

**Purpose.** Close a blocker with a resolution note and, when it was the last open blocker, put the task back where it was.

**Actors and permissions.** `blockers.resolve`: DEV own (raised by me or I am the owner employee), MGR team. Viewing via `blockers.view`.

**Wireframe: Resolve dialog (from list, board card, task detail)**

```text
+------------------------------ [ConfirmDialog] Resolve blocker ---------------------------+
| No VPN access  (HIGH, ACCESS)   Raised 10 Dec by A. Rao   Age 3 wd                        |
| Resolution note* [..................................................] (3-2000)            |
| Linked tasks: PRJ-12 (BLOCKED -> will return to IN_PROGRESS)                              |
|               PRJ-14 (has another open blocker -> stays BLOCKED)                          |
| Info: "Resolving the last open blocker restores the previous status."   [Cancel] [Resolve]|
+------------------------------------------------------------------------------------------+
| Blocker detail shows timeline: raised, escalated, resolved by + note. Resolved blocker is read-only. |
```

**Flow**

```mermaid
flowchart TD
  A[Resolve with note] --> B{In scope own or team? status OPEN? note valid?}
  B -- no --> E1[403/409/422 code]
  B -- yes --> C[Tx: lock blocker, linked tasks]
  C --> D[Set RESOLVED, resolvedAt, resolvedBy, note, audit]
  D --> F{For each linked task: other open blockers?}
  F -- yes --> G[Task stays BLOCKED]
  F -- no --> H{Task still BLOCKED?}
  H -- no --> I[Leave status as is, note in audit]
  H -- yes --> J[Transition to statusBeforeBlock via TSK-05, history row]
  G --> K[Outbox: notify raiser, owner, manager]
  I --> K
  J --> K
  K --> L[200]
```

**Business rules and validations**
1. Only OPEN blockers resolve: `BLOCKER_ALREADY_RESOLVED` (409) for RESOLVED, `BLOCKER_CANCELLED` for CANCELLED. A resolved blocker cannot be reopened; a new one is raised.
2. Scope: DEV must be the raiser or the owner employee; MGR must manage the task assignee's team; else `BLOCKER_NOT_IN_SCOPE` (403). Owner may be a team or external name; then only the raiser or a manager can resolve.
3. `resolutionNote` 3..2000 required (`BLOCKER_RESOLUTION_NOTE_REQUIRED`).
4. Restoration: for each linked task with no other OPEN blocker linked, if the task is still BLOCKED it returns to `statusBeforeBlock`. If the task has moved on (for example the manager cancelled it, status no longer BLOCKED) its status is untouched and the audit notes `RESTORE_SKIPPED`.
5. If `statusBeforeBlock` is no longer a valid target (for example the task was reassigned to someone and TSK-05 forbids it) the service falls back to IN_PROGRESS when it was IN_REVIEW or IN_PROGRESS, else TODO, and writes the reason to history.
6. Concurrency: blocker and task rows are locked in a fixed order (task ids ascending, then blocker). Two blockers on one task resolved at the same time restore the status exactly once, by the transaction that sees no other OPEN blocker after the other has committed. Task `rowVersion` is advanced once.
7. A task with an open blocker cannot be COMPLETED (enforced by TSK-05, error `TASK_HAS_OPEN_BLOCKERS`); this feature keeps that invariant true: the count is evaluated inside the same transaction.
8. Resolve sets duration = working days between raised and resolved (stored for reports), plus `resolutionSource=USER`.
9. Notifications to raiser, owner employee and manager through the outbox, after commit, deduplicated per `(blockerId, recipient)`.
10. Audit records old and new values for blocker and each task status restored.
11. Cancelling a task (TSK-05) with open blockers cancels those blockers (`status CANCELLED`, `resolutionSource SYSTEM_TASK_CANCELLED`), shared blockers only unlink that task (BLK-05).

**UI states.** Loading; Empty n/a; Error with code; Forbidden: Resolve button hidden for users out of scope, detail shows read-only; Stale: another user resolved first gives 409 `BLOCKER_ALREADY_RESOLVED` and the dialog closes with a refresh.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| PATCH | /api/v1/blockers/{id}/resolve | blockers.resolve | resolutionNote, rowVersion | 200 blocker + affected tasks[] (restoredTo or stayed) | `BLOCKER_RESOLUTION_NOTE_REQUIRED`, `BLOCKER_ALREADY_RESOLVED`, `BLOCKER_CANCELLED`, `BLOCKER_NOT_IN_SCOPE`, `BLOCKER_NOT_FOUND`, `CONCURRENCY_CONFLICT` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| BLK-S44 | Given a task BLOCKED from IN_PROGRESS with one open blocker, when resolved, then RESOLVED and task back to IN_PROGRESS with history | Integration |
| BLK-S45 | Given two open blockers on a task, when resolving one, then task stays BLOCKED; resolving the second restores the original status | Integration |
| BLK-S46 | Given blockers resolved in the opposite order, then restoration still goes to the same original status | Unit |
| BLK-S47 | Given both blockers resolved concurrently, then task restored exactly once and ends in the original status | Integration |
| BLK-S48 | Given a missing or 2-char note, then 422 BLOCKER_RESOLUTION_NOTE_REQUIRED | Unit |
| BLK-S49 | Given resolving an already resolved blocker, then 409 BLOCKER_ALREADY_RESOLVED and no second notification | Integration |
| BLK-S50 | Given a developer who neither raised nor owns it, then 403 BLOCKER_NOT_IN_SCOPE | Integration |
| BLK-S51 | Given the owner employee (not raiser), then resolve succeeds | Integration |
| BLK-S52 | Given a manager of another team, then 403; the assignee's manager succeeds | Integration |
| BLK-S53 | Given the task was cancelled while BLOCKED, when its blocker is resolved, then status untouched and audit shows RESTORE_SKIPPED | Integration |
| BLK-S54 | Given statusBeforeBlock IN_REVIEW is invalid after reassignment, then fallback IN_PROGRESS with reason in history | Unit |
| BLK-S55 | Given resolve, then duration in working days is stored (Fri raise, Tue resolve = 2) | Unit |
| BLK-S56 | Given a task with an open blocker, when TSK-05 tries COMPLETED, then 422 TASK_HAS_OPEN_BLOCKERS; after resolution it succeeds | Integration |
| BLK-S57 | Given two tabs, when stale rowVersion is used, then 409 CONCURRENCY_CONFLICT | Integration |
| BLK-S58 | Given ADM or REV, then 403 | Integration |
| BLK-S59 | Given the dialog, then linked tasks preview shows which tasks will be restored and which stay BLOCKED | Component |
| BLK-S60 | Given a developer resolves from the list, then the task shows previous status and the blocker moves to Resolved | E2E |

---

## BLK-05: One blocker linked to many tasks; dependency auto-resolve (P2)

**Purpose.** Model a shared problem once (broken pipeline, missing access for a team) across many tasks, and unblock automatically when the task it depends on completes.

**Actors and permissions.** `blockers.raise` to create or link, `blockers.resolve` to resolve or unlink (own or team scope per BLK-04), `blockers.view` to see. Auto-resolve is performed by the system.

**Wireframe: Linked tasks panel on Blocker detail, and multi-select in Raise dialog**

```text
| Raise dialog extra:  Tasks* [x] PRJ-12  [x] PRJ-14  [x] PRJ-31  [+ Add task]  (max 50)   |
| Blocker detail: Linked tasks [DataTable]                                                  |
| Task    | Project  | Assignee | Status before | Task status now | Linked   | Action       |
| PRJ-12  | Billing  | A. Rao   | IN_PROGRESS   | BLOCKED         | 10 Dec   | [Unlink]     |
| PRJ-14  | Billing  | B. Nair  | TODO          | BLOCKED         | 11 Dec   | [Unlink]     |
| [+ Link task] (PermissionGate blockers.raise)                                             |
| Dependency: waits for PRJ-40 (IN_PROGRESS)  "Auto-resolves when PRJ-40 is COMPLETED"       |
```

**Flow**

```mermaid
sequenceDiagram
  participant TSK as TaskService (TSK-05)
  participant EV as TaskCompleted event
  participant BS as BlockerService
  participant DB as Blockers
  TSK->>EV: task PRJ-40 COMPLETED (committed)
  EV->>BS: handle(taskId)
  BS->>DB: find OPEN DEPENDENCY blockers with dependencyTaskId = PRJ-40
  loop each blocker
    BS->>BS: resolve as SYSTEM, note "Dependency PRJ-40 completed", restore tasks per BLK-04
    BS->>DB: audit actor SYSTEM, outbox notify raiser and owner
  end
  Note over BS: dependency CANCELLED instead: do not resolve, notify raiser and manager
```

**Business rules and validations**
1. A blocker links to 1..50 tasks (`BLOCKER_TASKS_INVALID`); the caller must have access (assignee or member) to every task, else the whole request fails (`BLOCKER_TASK_NOT_ACCESSIBLE`, no partial create). Tasks may be in different projects.
2. Each link stores its own `statusBeforeBlock`; each task becomes BLOCKED independently. A task already BLOCKED keeps its original value.
3. Linking an extra task to an OPEN blocker: same checks as BLK-01; resolved or cancelled blockers cannot be linked (`BLOCKER_NOT_OPEN`).
4. Unlinking a task (raiser, owner or manager): the task is restored if it has no other open blocker (BLK-04 rule 4). Unlinking the last task cancels the blocker (`CANCELLED`, note "No linked tasks"). 
5. Resolving the blocker resolves it for every linked task, and each task is restored independently (BLK-04).
6. Dependency auto-resolve: for blockers of type DEPENDENCY with `dependencyTaskId`, when that task becomes COMPLETED the blocker is resolved (resolutionSource SYSTEM_DEPENDENCY, resolvedBy null, note auto-filled). Processing is idempotent (blocker must still be OPEN) and triggered after the task transition commits (outbox event), so a rollback never resolves it.
7. If the dependency task is CANCELLED, the blocker stays OPEN and the manager and raiser are notified once (`BLOCKER_DEPENDENCY_CANCELLED` notification code); it will escalate normally.
8. If the dependency task is reopened after auto-resolve, nothing is re-blocked automatically; the developer raises a new blocker.
9. Cycle detection (BLK-01 rule 4) considers the full dependency graph across blockers.
10. Shared ENVIRONMENT blockers: notifications are grouped, one message per recipient listing all tasks (no N emails for N tasks).
11. All link, unlink and auto-resolve actions are audited.

**UI states.** Loading linked tasks skeleton; Empty ("No linked tasks" cannot occur for an OPEN blocker; shown for cancelled); Error; Forbidden: link/unlink buttons hidden without scope; Stale: linking a task that was meanwhile completed gives `BLOCKER_TASK_CLOSED` for that task.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/blockers | blockers.raise | taskIds[] plus BLK-01 fields | 201 | `BLOCKER_TASKS_INVALID`, `BLOCKER_TASK_NOT_ACCESSIBLE`, `BLOCKER_TASK_CLOSED` |
| POST | /api/v1/blockers/{id}/tasks | blockers.raise | taskId, rowVersion | 200 | `BLOCKER_NOT_OPEN`, `BLOCKER_TASK_CLOSED`, `BLOCKER_TASK_ALREADY_LINKED` |
| DELETE | /api/v1/blockers/{id}/tasks/{taskId} | blockers.resolve | rowVersion | 200 | `BLOCKER_NOT_IN_SCOPE`, `BLOCKER_NOT_OPEN` |
| internal | `DependencyResolvedHandler.Handle(TaskCompleted)` | system | taskId | counts | none |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| BLK-S61 | Given one environment blocker raised for 3 tasks, then all 3 are BLOCKED, each with its own statusBeforeBlock, one grouped notification per recipient | Integration |
| BLK-S62 | Given a missing access on one of the 3 tasks, then 403 for the whole request and nothing created | Integration |
| BLK-S63 | Given the blocker resolved, then each task is restored to its own previous status | Integration |
| BLK-S64 | Given unlinking one task that has no other blocker, then only that task is restored and the blocker stays OPEN | Integration |
| BLK-S65 | Given unlinking the last task, then the blocker becomes CANCELLED | Integration |
| BLK-S66 | Given a DEPENDENCY blocker on PRJ-40, when PRJ-40 is COMPLETED, then the blocker is auto-resolved with SYSTEM_DEPENDENCY and the task restored | Integration |
| BLK-S67 | Given the TaskCompleted event delivered twice, then the blocker is resolved once and one notification | Integration |
| BLK-S68 | Given the completing transaction rolled back, then the blocker stays OPEN | Integration |
| BLK-S69 | Given the dependency task is CANCELLED, then the blocker stays OPEN and manager and raiser are notified once | Integration |
| BLK-S70 | Given a task blocked by two blockers, one auto-resolved, then it stays BLOCKED until the second is resolved | Integration |
| BLK-S71 | Given 51 tasks, then 422 BLOCKER_TASKS_INVALID | Unit |
| BLK-S72 | Given linking a task to a RESOLVED blocker, then 422 BLOCKER_NOT_OPEN | Unit |
| BLK-S73 | Given a dependency cycle through two blockers, then 422 BLOCKER_DEPENDENCY_CYCLE | Unit |
| BLK-S74 | Given the Linked tasks panel, when Unlink is clicked, then a confirm shows which task will be restored | Component |
| BLK-S75 | Given a shared pipeline blocker, a lead resolves once and all affected developers' tasks return to their previous statuses | E2E |
