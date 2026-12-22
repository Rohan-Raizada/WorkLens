# TMS: Timesheets (TMS-01 .. TMS-04)

Conventions (ProblemDetails, warning acknowledgement, `rowVersion` concurrency, dates, shared components) are in `work-logs.md` section 0. Expected hours come from `leave-and-holidays.md` LVE-05. Scenario IDs `TMS-Snn` are the contract for the test suite.

## 0. Module model

- **Timesheet**: one row per `(employeeId, weekStart)`, created lazily on first read or submit. `status`: `OPEN | SUBMITTED | RETURNED | APPROVED` (enum `TimesheetStatus`). Fields: `weekStart` (DateOnly, equals the configured week start), `submittedAt`, `approverId` (the employee's reporting manager at submit time), `decidedBy`, `decidedAt`, `decisionComment`, `snapshot` (per day: expected minutes, logged minutes, reason code, leave fraction, holiday id; plus totals), `unlockedAt`, `unlockedBy`, `unlockReason`, `editableUntil?`, `rowVersion`.
- **TimesheetEvent** (history): SUBMITTED, RECALLED, RETURNED, APPROVED, UNLOCKED, CORRECTION_REQUESTED, CORRECTION_APPROVED, CORRECTION_REJECTED, with actor, comment and instant. Everything is also audited (ADT-02).
- **CorrectionRequest** (TMS-04): `id, timesheetId, requestedBy, reason, proposedChanges (text), status PENDING | APPROVED | REJECTED | WITHDRAWN, decidedBy, decisionComment`.
- **Logged minutes for the check** = sum of non-deleted logs of the week that count as work (task logs and activity types with `CountsAsWork`). Settings: `timesheet.toleranceMinutes` [0], `timesheet.unlockWindowDays` [7], `timesheet.correctionWindowDays` [30].
- Locking contract with LOG (decision B11): while **APPROVED**, log create, edit and delete are rejected (`WORKLOG_PERIOD_LOCKED`), leave approval is blocked (`LEAVE_PERIOD_LOCKED`), and event auto-logs are deferred (`BLOCKED_LOCKED`). While SUBMITTED, the week is **not** locked (exact behavior when logs change during SUBMITTED — auto-reopen to OPEN vs flag stale — to be confirmed before Phase 4). While RETURNED, or OPEN after unlock until `editableUntil`, the edit window is bypassed.
- Who approves: the reporting manager (holder of `timesheets.approve` with team scope over the employee). Managers submit their own timesheet; their reporting manager approves it. ADM and REV have no timesheet permissions (ADM also cannot create logs).

---

## TMS-01: Weekly timesheet view and submit

**Purpose.** Show the week generated from logs against expected hours and let the developer submit it only when it is complete.

**Actors and permissions.** `timesheets.submit` (DEV, MGR), scope self. Viewing a team member's sheet uses `timesheets.approve` (team) from the queue (TMS-02).

**Wireframe: Timesheet week (`/timesheets/{weekStart}`)**

```text
| [PageHeader] Timesheet   < Dec 07 - Dec 13, 2026 >  [DatePicker week]   [StatusBadge OPEN]  |
| Banner: RETURNED by S. Menon: "Missing Tue log" | APPROVED (locked) | UNLOCKED until 20 Dec |
| [WeekGrid] read-only (edit in Week grid /logs/week)                                          |
| Target                | Mon 07 | Tue 08 | Wed 09 | Thu 10 | Fri 11 | Sat 12 | Sun 13 | Total   |
| PRJ-12 Fix rounding   | 4h 00  | 2h 00  |  --    | 1h 30  |  --    |  --    |  --    | 7h 30   |
| Learn&Code event      |  --    |  --    | 2h 00  |  --    |  --    |  --    |  --    | 2h 00   |
| Stand-up              | 0h 30  | 0h 30  | 0h 30  | 0h 30  | 0h 30  |  --    |  --    | 2h 30   |
| Logged                | 4h 30  | 2h 30  | 2h 30  | 2h 00  | 0h 30  | 0h     | 0h     | 12h 00  |
| Expected              | 8h 00  | 8h 00  | 4h 00  | 8h 00  | HOL    | WK-OFF | WK-OFF | 28h 00  |
| Day status            | SHORT  | SHORT  | SHORT  | SHORT  | n/a    | n/a    | n/a    |         |
| Wed 09: Half-day leave (approved)    Fri 11: Holiday                                          |
| Validation panel: "Mon: 4h 30 of 8h 00 (short 3h 30)" ... [Go to day] links                   |
| Comment to manager [.....................]    [Recall] (when SUBMITTED)   [Submit week]       |
| [EmptyState] no logs and nothing expected | Forbidden: team view without scope                |
```

**Flow**

```mermaid
flowchart TD
  A[Click Submit week] --> B{Status OPEN or RETURNED? weekStart valid? employee active?}
  B -- no --> E1[409 TIMESHEET_INVALID_STATE / 422 TIMESHEET_INVALID_WEEK_START]
  B -- yes --> C{All days up to today evaluated; any future working days?}
  C -- future days with expected > 0 --> E2[422 TIMESHEET_WEEK_NOT_COMPLETE]
  C -- ok --> D[Compute per day: logged vs expected via LVE-05]
  D --> F{Each working day: logged >= expected - tolerance, or approved leave covers it?}
  F -- no --> G[422 TIMESHEET_INCOMPLETE with violations by day]
  F -- yes --> H{Pending leave on any day?}
  H -- yes --> I[422 TIMESHEET_PENDING_LEAVE with dates]
  H -- no --> J[Tx: store snapshot, status SUBMITTED, lock logs, history, audit]
  J --> K[Outbox: notify approver]
  K --> L[200]
```

**Business rules and validations**
1. `weekStart` must equal the configured week start day (`TIMESHEET_INVALID_WEEK_START`). Weeks before the employee's join week or after the current week: view allowed for past only; submit for a future week is `TIMESHEET_WEEK_NOT_COMPLETE`.
2. Submit allowed from status OPEN or RETURNED only (`TIMESHEET_INVALID_STATE` for SUBMITTED and APPROVED). Submitting twice does not create a second submission (second call returns 409).
3. Per working day D (expected > 0 from LVE-05): pass if `loggedMinutes >= expectedMinutes - toleranceMinutes` (more than expected is fine). Days with expected = 0 (holiday, week-off, full leave, not employed) need nothing. A half-day-leave day expects the remaining half (e.g. 240). Failure reports `violations[{date, expectedMinutes, loggedMinutes, reason}]` under `TIMESHEET_INCOMPLETE`.
4. Only **approved** leave reduces expectation (already inside LVE-05). A **pending** leave touching the week blocks submit with `TIMESHEET_PENDING_LEAVE` (employee must wait, cancel or get a decision).
5. Days after today (employee's local date) with expected > 0 block submit (`TIMESHEET_WEEK_NOT_COMPLETE`); on the last working day itself submit is allowed once logged minutes meet expected.
6. Work on a week-off or holiday flagged as working holiday counts toward totals but is not required; it never offsets a short working day (per-day check, not weekly average).
7. Event logs count toward expected hours only for activity types with CountsAsWork.
8. Employees who joined or left mid-week are checked only on employed days (LVE-05); a week with zero expected minutes submits with no logs (e.g. a full leave week).
9. Submit stores the immutable `snapshot` (expected, logged, reason per day). From then on the stored numbers are shown even if holidays or leave change later. `approverId` is fixed at submit; an employee without a reporting manager gets `TIMESHEET_NO_APPROVER`.
10. SUBMITTED weeks are **not** locked (decision B11; lock applies only on manager approval). **Recall** by the employee is allowed while SUBMITTED and before a decision (`TIMESHEET_RECALL_NOT_ALLOWED` otherwise); status returns to OPEN, history row written.
11. Deactivated employees cannot submit. A manager cannot submit someone else's sheet.
12. DST and week boundaries: all dates are local `DateOnly`; weeks crossing a DST change or the year end behave like any other week.
13. Concurrency: submit uses `rowVersion`; a log saved in another tab between view and submit changes totals and the server recomputes at submit time (the server never trusts client totals).
14. Submit is audited (snapshot totals).

**UI states.** Loading skeleton; Empty `[EmptyState]` ("Nothing expected this week") when expected is 0 and no logs, Submit still enabled; Error banner; Forbidden: viewing another person's sheet without scope shows 403; Stale: banner "Logs changed since you opened this page" with Refresh; Submit disabled when violations are shown client-side (server still authoritative).

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/timesheets/{weekStart}?employeeId= | timesheets.submit (self) / timesheets.approve (team) | week, optional employee | timesheet, days, violations preview | `TIMESHEET_INVALID_WEEK_START`, `FORBIDDEN` |
| POST | /api/v1/timesheets/{weekStart}/submit | timesheets.submit | comment?, rowVersion | 200 timesheet SUBMITTED | `TIMESHEET_INVALID_STATE`, `TIMESHEET_INCOMPLETE`, `TIMESHEET_PENDING_LEAVE`, `TIMESHEET_WEEK_NOT_COMPLETE`, `TIMESHEET_NO_APPROVER`, `CONCURRENCY_CONFLICT` |
| POST | /api/v1/timesheets/{weekStart}/recall | timesheets.submit | rowVersion | 200 OPEN | `TIMESHEET_RECALL_NOT_ALLOWED` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TMS-S01 | Given Mon-Fri each logged 480 min, when submitting on Friday, then 200 SUBMITTED, snapshot stored, approver notified | Integration |
| TMS-S02 | Given Tuesday logged 420 of 480 with tolerance 0, then 422 TIMESHEET_INCOMPLETE listing Tuesday; with tolerance 60 it passes | Unit |
| TMS-S03 | Given more than expected on a day (600 of 480), then passes | Unit |
| TMS-S04 | Given approved full-day leave on Wed with no logs, then Wed needs nothing and submit passes | Unit |
| TMS-S05 | Given approved half-day leave and 240 logged, then the day passes; 200 logged fails | Unit |
| TMS-S06 | Given PENDING leave in the week, then 422 TIMESHEET_PENDING_LEAVE | Integration |
| TMS-S07 | Given a holiday on Fri with no logs, then passes; given a week-off flagged work logged, then does not offset a short Tuesday | Unit |
| TMS-S08 | Given submit on Wednesday for the current week with expected hours Thursday and Friday, then 422 TIMESHEET_WEEK_NOT_COMPLETE | Unit |
| TMS-S09 | Given an employee who joined Wednesday, then Mon-Tue are not required and Wed-Fri are | Unit |
| TMS-S10 | Given an employee whose last working day is Thursday, then Fri is not required | Unit |
| TMS-S11 | Given a week fully covered by approved leave, then submit succeeds with zero logs | Unit |
| TMS-S12 | Given event logs of a CountsAsWork=false type, then they do not count toward expected | Unit |
| TMS-S13 | Given status SUBMITTED or APPROVED, when submitting again, then 409 TIMESHEET_INVALID_STATE and no second history row | Integration |
| TMS-S14 | Given status RETURNED, when fixed and resubmitted, then 200 and a new snapshot replaces the old | Integration |
| TMS-S15 | Given SUBMITTED, when the employee recalls, then OPEN and logs editable; after APPROVED recall gives TIMESHEET_RECALL_NOT_ALLOWED | Integration |
| TMS-S16 | Given SUBMITTED, when creating or deleting a log in the week, then 422 WORKLOG_PERIOD_LOCKED | Integration |
| TMS-S17 | Given a holiday added after submit, then the snapshot and displayed expected are unchanged | Integration |
| TMS-S18 | Given weekStart not on the configured week start, then 422 TIMESHEET_INVALID_WEEK_START | Unit |
| TMS-S19 | Given week 28 Dec 2026 to 3 Jan 2027 and a DST-change week, then totals and checks are correct per date | Unit |
| TMS-S20 | Given no reporting manager, then 422 TIMESHEET_NO_APPROVER | Integration |
| TMS-S21 | Given a log saved in another tab after the page loaded, when submitting, then server recomputes and result reflects the new totals | Integration |
| TMS-S22 | Given ADM or REV, then 403 on submit; a DEV requesting a colleague's sheet gets 403 | Integration |
| TMS-S23 | Given the page, then violations render with Go to day links and Submit shows the confirm dialog with totals | Component |
| TMS-S24 | Given a developer completes the week and submits, then status chip shows SUBMITTED and the grid becomes read-only | E2E |

---

## TMS-02: Approve or return with comments

**Purpose.** The manager reviews each submitted week and either approves it (locking it) or returns it with comments.

**Actors and permissions.** `timesheets.approve` (MGR), scope team. Nobody approves their own timesheet.

**Wireframe: Approvals queue (`/timesheets/approvals`) and review panel**

```text
| [PageHeader] Timesheet approvals    Status [SUBMITTED v]  Week [..]  Employee [v]           |
| [DataTable]                                                                                  |
| Employee | Week          | Submitted   | Logged / Expected | Leave | Flags         | Action   |
| A. Rao   | 07-13 Dec     | 12 Dec 18:02| 40h / 40h         | 0     | Overrun task  | [Review] |
| B. Nair  | 07-13 Dec     | 13 Dec 09:10| 38h / 36h         | 1 day | Weekend work  | [Review] |
| Review panel: same [WeekGrid] as TMS-01 (snapshot values) + totals, leaves, events, blockers |
| Employee comment: "..."   Comment* [....................] (required to return)               |
|                                         [Return to employee]  [Approve]                      |
| [ConfirmDialog] Approve: "The week will be locked." | [EmptyState] "No timesheets waiting"   |
```

**Flow**

```mermaid
sequenceDiagram
  participant M as Manager
  participant API as TimesheetsController
  participant S as TimesheetService
  participant L as Logs and notifications
  M->>API: PATCH /timesheets/{id}/approve {rowVersion}
  API->>S: load timesheet, check scope
  alt not in scope
    S-->>M: 403 TIMESHEET_NOT_IN_SCOPE
  else self
    S-->>M: 422 TIMESHEET_SELF_APPROVAL
  else status not SUBMITTED
    S-->>M: 409 TIMESHEET_INVALID_STATE
  else stale rowVersion
    S-->>M: 409 CONCURRENCY_CONFLICT
  else ok
    S->>S: APPROVED, decidedBy/At, history, audit
    S->>L: outbox: notify employee
    S-->>M: 200
  end
  M->>API: PATCH /timesheets/{id}/return {comment, rowVersion}
  API->>S: comment required, status SUBMITTED -> RETURNED, logs unlocked (edit window bypass)
```

**Business rules and validations**
1. Only SUBMITTED timesheets can be approved or returned (`TIMESHEET_INVALID_STATE`); repeating a decision is 409, not silently accepted.
2. Scope: employee in the approver's team (`TIMESHEET_NOT_IN_SCOPE`, 403); not self (`TIMESHEET_SELF_APPROVAL`).
3. Return requires a comment 5..1000 (`TIMESHEET_COMMENT_REQUIRED`); approve comment optional (<= 1000).
4. Approve uses the stored snapshot (no recompute). It does not re-check hours (they were validated at submit and logs are locked since).
5. Approve sets APPROVED and keeps logs locked (TMS-03). Return sets RETURNED, logs become editable regardless of the edit window until resubmission (`editableUntil` is not used for RETURNED; the status itself bypasses).
6. Stale `rowVersion` (employee recalled at the same moment) gives `CONCURRENCY_CONFLICT`; the manager sees current status.
7. Queue shows only team timesheets, default filter SUBMITTED, oldest first. Page size <= 100. No bulk approval in this release (each week is reviewed).
8. If the approver left the company or lost team scope after submit, any manager with team scope over the employee may decide (`approverId` is informational).
9. Employee is notified of both outcomes (outbox, after commit); decisions are audited with comment.
10. Manager absence or delegation is out of scope for this release (see report).

**UI states.** Loading skeleton; Empty "No timesheets waiting"; Error with retry; Forbidden: approvals route needs `timesheets.approve` (403 page otherwise); Stale: decision on a changed row shows "This timesheet was changed" and reloads.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/timesheets/approvals?status=&weekStart=&employeeId=&page= | timesheets.approve | filters | paged queue | `FORBIDDEN` |
| GET | /api/v1/timesheets/{id} | timesheets.approve (team) | none | timesheet with snapshot | `TIMESHEET_NOT_FOUND`, `TIMESHEET_NOT_IN_SCOPE` |
| PATCH | /api/v1/timesheets/{id}/approve | timesheets.approve | comment?, rowVersion | 200 | `TIMESHEET_INVALID_STATE`, `TIMESHEET_NOT_IN_SCOPE`, `TIMESHEET_SELF_APPROVAL`, `CONCURRENCY_CONFLICT` |
| PATCH | /api/v1/timesheets/{id}/return | timesheets.approve | comment, rowVersion | 200 | `TIMESHEET_COMMENT_REQUIRED`, `TIMESHEET_INVALID_STATE`, `TIMESHEET_NOT_IN_SCOPE`, `CONCURRENCY_CONFLICT` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TMS-S25 | Given a SUBMITTED team timesheet, when approved, then APPROVED, decidedBy and history set, employee notified, logs stay locked | Integration |
| TMS-S26 | Given a return with comment, then RETURNED, logs editable even if older than the edit window, employee notified with the comment | Integration |
| TMS-S27 | Given return without comment or 4 chars, then 422 TIMESHEET_COMMENT_REQUIRED | Unit |
| TMS-S28 | Given a manager of another team, then 403 TIMESHEET_NOT_IN_SCOPE | Integration |
| TMS-S29 | Given a manager approving their own sheet, then 422 TIMESHEET_SELF_APPROVAL | Unit |
| TMS-S30 | Given a status other than SUBMITTED, then 409 TIMESHEET_INVALID_STATE for approve and return | Unit |
| TMS-S31 | Given the employee recalls while the manager approves with the old rowVersion, then 409 and status unchanged | Integration |
| TMS-S32 | Given approve twice (double click), then second returns 409 and one history row | Integration |
| TMS-S33 | Given holiday edited after submit, then approve shows and keeps the snapshot values | Integration |
| TMS-S34 | Given a DEV or ADM calling approve, then 403 | Integration |
| TMS-S35 | Given the original approver was removed, then another team manager can approve | Integration |
| TMS-S36 | Given the queue, then only team sheets appear, sorted oldest submitted first, and filters work | Integration |
| TMS-S37 | Given the Return dialog, then Return stays disabled until a comment is typed; Approve asks for confirmation | Component |
| TMS-S38 | Given the manager approves a developer's week and the developer sees APPROVED with a lock banner | E2E |

---

## TMS-03: Lock on approval; unlock by manager with reason

**Purpose.** Protect approved data from changes, and allow a controlled, audited unlock when a correction is needed.

**Actors and permissions.** Lock is automatic on approval. Unlock: `timesheets.unlock` (MGR), scope team, never own sheet.

**Wireframe: Locked banner and Unlock dialog (on timesheet view and review panel)**

```text
| [StatusBadge APPROVED] Locked on 14 Dec 10:12 by S. Menon.   [Unlock] [PermissionGate unlock] |
| History: 12 Dec submitted | 14 Dec approved | 17 Dec unlocked by S. Menon "Wrong project"       |
+------------------------------ [ConfirmDialog] Unlock timesheet ----------------------------+
| Week 07-13 Dec for A. Rao will become editable until 24 Dec 2026 (7 days) and must be      |
| resubmitted.   Reason* [..........................................] (10-500)                 |
|                                                                [Cancel] [Unlock]            |
+---------------------------------------------------------------------------------------------+
| Locked indicators elsewhere: Day view and Week grid show lock icon, tooltip "Week approved". |
```

**Flow**

```mermaid
flowchart TD
  A[Manager clicks Unlock] --> B{Status APPROVED?}
  B -- no --> E1[409 TIMESHEET_INVALID_STATE]
  B -- yes --> C{Team scope, not own sheet?}
  C -- no --> E2[403 TIMESHEET_NOT_IN_SCOPE / 422 TIMESHEET_SELF_UNLOCK]
  C -- yes --> D{Reason 10..500?}
  D -- no --> E3[422 TIMESHEET_UNLOCK_REASON_REQUIRED]
  D -- yes --> F[Tx: status OPEN, editableUntil = now + unlockWindowDays, clear snapshot approval, history, audit old/new]
  F --> G[Outbox: notify employee]
  G --> H[Employee edits logs, resubmits per TMS-01]
```

**Business rules and validations**
1. Lock semantic (decision B11): for **APPROVED** weeks only, logs of the employee in that week cannot be created, edited or deleted; event auto-logs for the week are deferred; leave approvals touching the week are rejected; holiday changes do not alter the snapshot.
2. Unlock allowed only from APPROVED (`TIMESHEET_INVALID_STATE` for others: a SUBMITTED sheet is returned instead).
3. Reason 10..500 (`TIMESHEET_UNLOCK_REASON_REQUIRED`). Scope: team (`TIMESHEET_NOT_IN_SCOPE`); own sheet (`TIMESHEET_SELF_UNLOCK`).
4. Unlock sets status OPEN, records `unlockedAt`, `unlockedBy`, `unlockReason`, sets `editableUntil = now + timesheet.unlockWindowDays` (7). Until `editableUntil` the edit window is bypassed for the week (LOG contract (b)); after it expires without resubmission the week is no longer editable and the manager must unlock again. Resubmission (TMS-01) or `editableUntil` passing ends the bypass.
5. Every unlock is audited with actor, reason, old status APPROVED, new status OPEN. Unlock history is visible to the employee and the approver.
6. The previous snapshot is kept in history; the next submit creates a new snapshot.
7. Unlocking does not allow a manager to edit logs (only the owner edits); this release has no manager edit on behalf.
8. Concurrent unlock and unlock: second gets `TIMESHEET_INVALID_STATE` (status already OPEN) or `CONCURRENCY_CONFLICT`.
9. Reports (RPT) treat OPEN-after-unlock weeks as not final until re-approved.

**UI states.** Loading; Empty n/a; Error; Forbidden: Unlock button hidden without `timesheets.unlock` or out of scope; Stale: "Status changed" refresh.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/timesheets/{id}/unlock | timesheets.unlock | reason, rowVersion | 200 timesheet OPEN with editableUntil | `TIMESHEET_UNLOCK_REASON_REQUIRED`, `TIMESHEET_INVALID_STATE`, `TIMESHEET_NOT_IN_SCOPE`, `TIMESHEET_SELF_UNLOCK`, `CONCURRENCY_CONFLICT` |
| GET | /api/v1/timesheets/{id}/history | timesheets.approve or timesheets.submit (own) | none | events | `TIMESHEET_NOT_IN_SCOPE` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TMS-S39 | Given APPROVED, when the employee creates, edits or deletes a log in the week, then 422 WORKLOG_PERIOD_LOCKED | Integration |
| TMS-S40 | Given APPROVED, when a leave covering the week is approved, then 422 LEAVE_PERIOD_LOCKED | Integration |
| TMS-S41 | Given APPROVED and an event attendance marked, then the log is deferred as BLOCKED_LOCKED | Integration |
| TMS-S42 | Given APPROVED, when the manager unlocks with a 12-char reason, then OPEN, editableUntil +7 days, audit holds actor, reason, old and new status | Integration |
| TMS-S43 | Given reason shorter than 10 characters, then 422 TIMESHEET_UNLOCK_REASON_REQUIRED | Unit |
| TMS-S44 | Given a week older than the edit window and unlocked, then the employee can edit within editableUntil; after expiry edits fail again with WORKLOG_EDIT_WINDOW_EXPIRED | Integration |
| TMS-S45 | Given unlocked and edited, when resubmitted, then a new snapshot is stored and the bypass ends | Integration |
| TMS-S46 | Given status SUBMITTED, when unlock is attempted, then 409 TIMESHEET_INVALID_STATE | Unit |
| TMS-S47 | Given a manager unlocking their own sheet, then 422 TIMESHEET_SELF_UNLOCK | Unit |
| TMS-S48 | Given a manager of another team, then 403 TIMESHEET_NOT_IN_SCOPE | Integration |
| TMS-S49 | Given a DEV or ADM, then 403 | Integration |
| TMS-S50 | Given two managers unlock at once, then one succeeds and the other gets 409 | Integration |
| TMS-S51 | Given the history endpoint, then the employee sees submitted, approved, unlocked entries with reasons | Integration |
| TMS-S52 | Given the Unlock dialog, then Unlock is disabled until a valid reason is typed and the end-of-window date is shown | Component |
| TMS-S53 | Given a manager unlocks and the developer fixes a log and resubmits, then the manager approves again (full cycle) | E2E |

---

## TMS-04: Correction request on an approved week (P2)

**Purpose.** Let an employee formally ask for an approved week to be reopened, with a reason, instead of informal chasing.

**Actors and permissions.** Request: `timesheets.submit` (DEV, MGR) on own sheet (no dedicated code in the catalog). Decision: `timesheets.unlock` (MGR, team). Viewing own requests needs only authentication as owner.

**Wireframe: Request dialog (employee) and Corrections tab (manager)**

```text
Employee on an APPROVED week:   [Request correction]
+------------------------ [ConfirmDialog] Request correction -----------------------------+
| Week 07-13 Dec (approved 14 Dec)    Reason* [......................] (10-500)             |
| What needs to change* [ e.g. "Tue: move 2h from PRJ-12 to PRJ-20" ] (10-1000)             |
|                                                      [Cancel] [Send request]              |
Manager (Approvals page, tab "Corrections"):
| [DataTable] Employee | Week | Reason | Requested | Status | Actions                       |
| A. Rao | 07-13 Dec | Wrong project | 17 Dec | PENDING | [Approve and unlock] [Reject]       |
| Reject: Comment* required.   Employee sees status chip: PENDING/APPROVED/REJECTED/WITHDRAWN |
```

**Flow**

```mermaid
sequenceDiagram
  participant E as Employee
  participant API as CorrectionsController
  participant S as TimesheetService
  participant M as Manager
  E->>API: POST /timesheets/{id}/corrections {reason, proposedChanges}
  API->>S: APPROVED? within correction window? none pending?
  alt invalid
    S-->>E: 409/422 code
  else ok
    S-->>E: 201 PENDING, notify manager
  end
  M->>API: PATCH corrections/{cid}/approve
  API->>S: unlock (TMS-03 rules, reason = request reason) editableUntil +7d
  S-->>E: notify, status APPROVED, timesheet OPEN
  M->>API: PATCH corrections/{cid}/reject {comment}
  S-->>E: notify with comment, timesheet stays APPROVED
```

**Business rules and validations**
1. Only the employee can request, only for APPROVED timesheets (`TIMESHEET_INVALID_STATE`), within `timesheet.correctionWindowDays` (30) of the approval date (`TIMESHEET_CORRECTION_WINDOW_EXPIRED`).
2. One PENDING request per timesheet (`CORRECTION_ALREADY_PENDING`). Employee can withdraw a PENDING request (WITHDRAWN).
3. Reason 10..500 and proposed changes 10..1000 (`CORRECTION_FIELDS_INVALID`).
4. Approval is an unlock under TMS-03 rules (including `editableUntil`); the unlock reason is the request reason, and history links both events. Rejection needs a comment 5..1000 (`TIMESHEET_COMMENT_REQUIRED`) and leaves the sheet APPROVED.
5. Scope and self rules as TMS-03 (`TIMESHEET_NOT_IN_SCOPE`, `TIMESHEET_SELF_UNLOCK`); a manager's own correction request is decided by their reporting manager.
6. If the sheet is unlocked by other means while the request is PENDING, the request is auto-closed as APPROVED (no duplicate unlock).
7. Decisions notify the employee; everything is audited.
8. Closed requests are read-only history.

**UI states.** Loading; Empty "No correction requests"; Error; Forbidden: Corrections tab hidden without `timesheets.unlock`; Stale: request decided while open gives 409 `CORRECTION_NOT_PENDING`.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/timesheets/{id}/corrections | timesheets.submit (own) | reason, proposedChanges | 201 | `TIMESHEET_INVALID_STATE`, `TIMESHEET_CORRECTION_WINDOW_EXPIRED`, `CORRECTION_ALREADY_PENDING`, `CORRECTION_FIELDS_INVALID` |
| DELETE | /api/v1/timesheets/{id}/corrections/{cid} | timesheets.submit (own) | none | 204 | `CORRECTION_NOT_PENDING` |
| GET | /api/v1/timesheets/corrections?status= | timesheets.unlock (team) | filters | paged | `FORBIDDEN` |
| PATCH | /api/v1/timesheets/corrections/{cid}/approve | timesheets.unlock | rowVersion | 200 | `CORRECTION_NOT_PENDING`, `TIMESHEET_NOT_IN_SCOPE`, `TIMESHEET_SELF_UNLOCK`, `CONCURRENCY_CONFLICT` |
| PATCH | /api/v1/timesheets/corrections/{cid}/reject | timesheets.unlock | comment, rowVersion | 200 | `TIMESHEET_COMMENT_REQUIRED`, `CORRECTION_NOT_PENDING` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| TMS-S54 | Given an APPROVED week 10 days ago, when requesting, then 201 PENDING and manager notified | Integration |
| TMS-S55 | Given the week is OPEN, SUBMITTED or RETURNED, then 409 TIMESHEET_INVALID_STATE | Unit |
| TMS-S56 | Given approval 31 days ago, then 422 TIMESHEET_CORRECTION_WINDOW_EXPIRED; day 30 is allowed | Unit |
| TMS-S57 | Given a pending request, when a second is sent, then 409 CORRECTION_ALREADY_PENDING | Unit |
| TMS-S58 | Given manager approves, then the sheet is unlocked per TMS-03 with editableUntil, audit links request and unlock | Integration |
| TMS-S59 | Given manager rejects with comment, then sheet stays APPROVED and employee notified with comment | Integration |
| TMS-S60 | Given reject without comment, then 422 TIMESHEET_COMMENT_REQUIRED | Unit |
| TMS-S61 | Given the employee withdraws a pending request, then WITHDRAWN and the manager's queue no longer shows it | Integration |
| TMS-S62 | Given a different employee requests on someone else's sheet, then 403 | Integration |
| TMS-S63 | Given a manager of another team decides, then 403 TIMESHEET_NOT_IN_SCOPE | Integration |
| TMS-S64 | Given the sheet was unlocked directly while a request is pending, then the request closes as APPROVED and no second unlock occurs | Integration |
| TMS-S65 | Given the request dialog, then Send is disabled until both fields meet length rules, and status chip appears after sending | Component |
