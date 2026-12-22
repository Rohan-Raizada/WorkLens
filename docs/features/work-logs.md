# LOG: Work Logs (LOG-01 .. LOG-08)

Scope: logging time against a task or a company activity, day view, weekly grid, copy, templates, timer, missing-log indicators, working-holiday flagging. Scenario IDs `LOG-Snn` are the contract for the test suite.

## 0. Conventions used by this module (and referenced by EVT, LVE, BLK, TMS)

**Error format.** RFC 9457 ProblemDetails plus `code` (UPPER_SNAKE_CASE, from an `ErrorCodes` constants class), `errors[]` (field, code), `warnings[]` (code, message). Frontend maps `code` to a message key; no hard-coded text.

**Warnings need acknowledgement.** A rule that is a warning (not a hard stop) makes the first call return `409 WARNINGS_REQUIRE_ACK` with `warnings[]`. The client repeats the call with `acknowledgedWarnings: ["CODE", ...]`. Only codes the server actually raised are accepted; a stale ack is ignored.

**Concurrency.** Every mutable resource returns `rowVersion`. Updates send it back; a mismatch returns `409 CONCURRENCY_CONFLICT` with the current resource, so the UI can show a merge prompt.

**Dates.** `workDate` is a `DateOnly` in the employee's office time zone. "Today" always means today in that zone, never server UTC. Timestamps are UTC instants.

**Settings used (CFG-03).** Defaults in brackets.

| Key | Meaning |
|---|---|
| `worklog.dailyLimitMinutes` [1440] | Hard daily cap |
| `worklog.dailyWarnMinutes` [600] | Warning threshold (strictly greater than) |
| `worklog.minuteIncrement` [5] | Allowed: 1, 5, 10, 15, 30 |
| `worklog.editWindowDays` [7] | Create/edit/delete allowed when `workDate >= today - N` |
| `worklog.autoStartTask` [true] | First log on a TODO task moves it to IN_PROGRESS |
| `worklog.overrunPercent` [120] | Actual above this % of estimate raises the overrun flag |
| `workday.hoursPerDay` [8], `week.start` [MONDAY] | Shared with LVE-05 |
| `reminders.dailyLocalTime` [17:30] | LOG-07 job time |

**Shared components** (frontend): `[PageHeader]`, `[DataTable]`, `[FormField]`, `[DatePicker]`, `[DurationInput]`, `[ConfirmDialog]`, `[StatusBadge]`, `[EmptyState]`, `[PermissionGate]`, `[WeekGrid]`, `[WarningAckDialog]`.

**Work-log fields.** `id, employeeId, workDate, targetType (TASK|ACTIVITY), taskId | activityTypeId, categoryId, description (1..2000), outcomeNote (0..1000), minutes, startTime?, endTime?, pairedWithEmployeeId?, evidenceUrl?, isWorkingHoliday, workingHolidayReason?, compOffEligible, source (MANUAL|GRID|COPY|TEMPLATE|TIMER|EVENT), eventSessionId?, templateId?, rowVersion, deletedAt?`. Enums: `WorkLogTargetType`, `WorkLogSource`. Time strategy is chosen by input shape: minutes only = `ManualEntryStrategy`, start/end = `StartEndTimeStrategy`, event = `EventDurationStrategy`, timer = `TimerStrategy`. Validation is a chain of `IWorkLogRule` classes: `TargetRule, MinutesRule, FutureDateRule, EditWindowRule, PeriodLockRule, WorkingDayRule, TaskAccessRule, TaskStateRule, DailyLimitRule, OverlapRule, DuplicateRule`.

**Contract that other modules rely on.** (a) A week whose timesheet is **APPROVED** rejects log create/edit/delete (`WORKLOG_PERIOD_LOCKED`); `SUBMITTED` weeks are not locked (decision B11). (b) A week whose timesheet is RETURNED, or OPEN after an unlock, bypasses the edit window until resubmitted or `timesheet.unlockWindowDays` (default 7) passes. Without (b) an old week returned by a manager could never be fixed. (c) System logs (source EVENT) skip OverlapRule and DuplicateRule but count toward the daily total.

---

## LOG-01: Add a log (task log or activity log)

**Purpose.** Record minutes of work against exactly one task or one company activity for a date, with all Complexity-1 rules enforced.

**Actors and permissions.** `worklogs.create` (DEV, MGR), scope self. Viewing the totals uses `worklogs.view` self. ADM and REV cannot create logs.

**Wireframe: My Day (`/logs`)** (also hosts LOG-02, LOG-04, LOG-05, LOG-06, LOG-07 widgets)

```text
+----------------------------------------------------------------------------------------+
| [PageHeader] My Day            < Mon 09 Dec 2026 >  [DatePicker]   [Week grid] [Copy v] |
+----------------------------------------------------------------------------------------+
| Day total 6h 30m / Expected 8h 00m   [StatusBadge: PARTIAL]   Timer: [> Start]         |
+----------------------------------------------------------------------------------------+
| Add log        ( ) Task   ( ) Activity                                                 |
| Task*      [ Search tasks I can log on...............v ]   [+ Quick task] (TSK-08)      |
| Category*  [ Development v ]   Date* [DatePicker 2026-12-09]                            |
| Time*      [DurationInput 1h 30m]  or  Start [09:00] End [10:30]  (minutes derived)     |
| Description* [.............................................................] 0/2000   |
| Outcome note [.............................................................]            |
| [ ] Worked on a holiday/weekly off   Reason [......................]  (shown if non-work day)|
| Paired with [ employee v ] (optional)      Evidence URL [ https://... ] (optional)      |
|                                              [Cancel]  [Save log]  [Save and add another]|
+----------------------------------------------------------------------------------------+
| States: field errors inline | banner on top for rule errors | [WarningAckDialog] for    |
| warnings: "Day total will be 10h 30m (limit warning 10h). Log anyway?" [Cancel][Log]   |
+----------------------------------------------------------------------------------------+
```

**Flow**

```mermaid
flowchart TD
  A[Developer submits form] --> B{Shape valid? one target, minutes > 0, increment}
  B -- no --> E1[422 field errors]
  B -- yes --> C{Date rules: not future, in edit window, week not locked}
  C -- no --> E2[422 WORKLOG_FUTURE_DATE / EDIT_WINDOW_EXPIRED / PERIOD_LOCKED]
  C -- yes --> D{Working day via LVE-05, or flagged working holiday}
  D -- no --> E3[422 WORKLOG_ON_LEAVE_DAY / NON_WORKING_DAY]
  D -- yes --> F{Target access and state: assignee or member, task and project open}
  F -- no --> E4[403/422 TASK_NOT_ACCESSIBLE / TASK_CLOSED / PROJECT_CLOSED]
  F -- yes --> G{Daily total <= 1440 and no overlap}
  G -- no --> E5[422 DAILY_LIMIT_EXCEEDED / TIME_OVERLAP]
  G -- yes --> H{Warnings: > 10h, duplicate, overrun?}
  H -- yes, not acked --> W[409 WARNINGS_REQUIRE_ACK]
  W --> A
  H -- none or acked --> I[Tx: insert log, recalc totals, maybe task TODO to IN_PROGRESS, audit]
  I --> J[201 + totals + warnings recorded]
```

**Business rules and validations**
1. Exactly one of `taskId` / `activityTypeId`, matching `targetType`, else `WORKLOG_TARGET_INVALID`.
2. `minutes` is an integer, > 0 and <= 1440, else `WORKLOG_MINUTES_INVALID`; must be a multiple of `worklog.minuteIncrement`, else `WORKLOG_MINUTES_NOT_INCREMENT`.
3. With `startTime`+`endTime` (HH:mm local, `endTime` may be `24:00`): both must be on the same `workDate`, `end > start`, minutes are derived from real elapsed time (DST aware). If `minutes` is also sent it must equal the derived value, else `WORKLOG_MINUTES_MISMATCH`. A time that does not exist (spring-forward gap) is `WORKLOG_INVALID_LOCAL_TIME`; an ambiguous time (fall-back) resolves to the first occurrence. Cross-midnight work is entered as two logs.
4. `workDate <= today` (employee zone), else `WORKLOG_FUTURE_DATE`. For today, `endTime` cannot be later than now, else `WORKLOG_FUTURE_TIME`.
5. `workDate >= today - editWindowDays`, else `WORKLOG_EDIT_WINDOW_EXPIRED` (applies to backdated creation too; boundary day is allowed). Bypassed per Contract (b).
6. Week locked, `WORKLOG_PERIOD_LOCKED`.
7. Day total (all non-deleted logs for the day incl. this one) must be <= `dailyLimitMinutes`, else `WORKLOG_DAILY_LIMIT_EXCEEDED` (1440 allowed, 1445 not). Strictly greater than `dailyWarnMinutes` raises warning `WORKLOG_DAILY_WARNING_EXCEEDED`. The check runs under a per-employee-per-day lock so parallel requests cannot jointly exceed the cap.
8. Overlap: two logs of one employee with times overlap when `a.start < b.end && b.start < a.end` (half-open, adjacent is fine), else `WORKLOG_TIME_OVERLAP`. Logs without times never overlap.
9. Warning `WORKLOG_DUPLICATE_SUSPECTED` when another log has the same employee, date, target and minutes.
10. Non-working day (weekly off or holiday per LVE-05): rejected `WORKLOG_NON_WORKING_DAY` unless `isWorkingHoliday=true` with a reason (1..500, `WORKLOG_WORKING_HOLIDAY_REASON_REQUIRED`). The flag on a normal working day is `WORKLOG_WORKING_HOLIDAY_FLAG_INVALID`. Full-day approved leave is `WORKLOG_ON_LEAVE_DAY` and the flag does not override it. Flagged logs get `compOffEligible=true` (LOG-08). Half-day leave does not restrict logging.
11. Task target: caller must be assignee or project member, else `WORKLOG_TASK_NOT_ACCESSIBLE` (403). Task COMPLETED or CANCELLED: `WORKLOG_TASK_CLOSED`. Project COMPLETED or ARCHIVED: `WORKLOG_PROJECT_CLOSED`; ON_HOLD gives warning `WORKLOG_PROJECT_ON_HOLD`. Task BLOCKED and TODO are allowed (idle time goes to the BLOCKED_WAITING activity).
12. Category and activity type must be active (`CATEGORY_INACTIVE`, `ACTIVITY_TYPE_INACTIVE`). Task logs default the category from the task. Activity types flagged event-backed are logged only through attendance: `WORKLOG_ACTIVITY_REQUIRES_EVENT`.
13. `description` 1..2000 (`WORKLOG_DESCRIPTION_INVALID`), `outcomeNote` <= 1000. `pairedWithEmployeeId` must be an active employee other than self (`WORKLOG_PAIRED_INVALID`). `evidenceUrl` must be https and <= 500.
14. If `autoStartTask` and the task is TODO and the caller is the assignee, the task moves to IN_PROGRESS through the TSK-05 service (history row written).
15. After save, if task actual minutes > overrunPercent of estimate (estimate > 0) the task gets `isOverrun=true` once and the manager is notified (idempotent per task).
16. Audit row written in the same transaction (actor, entity, old = null, new = full values).

**UI states.** Loading: form disabled with skeleton for task picker. Empty: day with no logs shows `[EmptyState]` "No time logged for this day" with Add button. Error: server rule errors shown in a banner and on the field the error `field` names. Forbidden: `[PermissionGate]` hides the form, route shows 403 page. Stale: task closed or reassigned after the picker loaded returns `WORKLOG_TASK_CLOSED`; the picker refreshes.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/worklogs | worklogs.create | targetType, taskId/activityTypeId, workDate, categoryId, description, minutes or start/end, flags, acknowledgedWarnings | 201 log + dayTotals + warnings | all `WORKLOG_*` above, `WARNINGS_REQUIRE_ACK` |
| GET | /api/v1/worklogs/day-summary?date= | worklogs.view | date | totalMinutes, expectedMinutes, status | `DATE_INVALID` |
| GET | /api/v1/tasks/loggable?search= | worklogs.create | search text | tasks the caller may log on | none |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S01 | Given a member and an open task, when 90 min is logged for today, then 201, task/project/day totals include 90 | Integration |
| LOG-S02 | Given an active "Self-learning" activity type, when 60 min is logged, then 201 with targetType ACTIVITY and no task touched | Integration |
| LOG-S03 | Given both taskId and activityTypeId (or neither), when posting, then 422 WORKLOG_TARGET_INVALID | Unit |
| LOG-S04 | Given minutes 0 or -5 or 1441, when posting, then 422 WORKLOG_MINUTES_INVALID | Unit |
| LOG-S05 | Given increment 5, when minutes is 7, then 422 WORKLOG_MINUTES_NOT_INCREMENT; given increment 1 the same request passes | Unit |
| LOG-S06 | Given 1380 min already logged, when adding 60 then 201 (total 1440), when adding 65 then 422 WORKLOG_DAILY_LIMIT_EXCEEDED | Unit |
| LOG-S07 | Given 540 logged, when adding 60 (total 600) then no warning; when adding 65 then 409 WARNINGS_REQUIRE_ACK with WORKLOG_DAILY_WARNING_EXCEEDED, and 201 once acked | Unit |
| LOG-S08 | Given an employee in UTC-8 at 20:00 local on 9 Dec (already 10 Dec UTC), when logging 9 Dec then 201; logging 10 Dec then 422 WORKLOG_FUTURE_DATE | Unit |
| LOG-S09 | Given edit window 7 and today 16 Dec, when workDate is 9 Dec then 201; when 8 Dec then 422 WORKLOG_EDIT_WINDOW_EXPIRED | Unit |
| LOG-S10 | Given a non-assignee non-member, when logging on the task, then 403 WORKLOG_TASK_NOT_ACCESSIBLE | Integration |
| LOG-S11 | Given task COMPLETED or CANCELLED, when logging then 422 WORKLOG_TASK_CLOSED; after reopen then 201 | Integration |
| LOG-S12 | Given project COMPLETED, when logging on its open task, then 422 WORKLOG_PROJECT_CLOSED | Integration |
| LOG-S13 | Given approved full-day leave on the date, when logging (even with working-holiday flag), then 422 WORKLOG_ON_LEAVE_DAY | Integration |
| LOG-S14 | Given a public holiday, when logging without flag then 422 WORKLOG_NON_WORKING_DAY; with flag and reason then 201 and compOffEligible=true | Integration |
| LOG-S15 | Given a normal working day, when isWorkingHoliday=true, then 422 WORKLOG_WORKING_HOLIDAY_FLAG_INVALID | Unit |
| LOG-S16 | Given existing 10:00-11:00, when adding 09:00-10:30 then 422 WORKLOG_TIME_OVERLAP; when adding 11:00-12:00 then 201 | Unit |
| LOG-S17 | Given start 09:00 end 10:30, when minutes omitted then 90 derived; when minutes=60 sent then 422 WORKLOG_MINUTES_MISMATCH; 00:00-24:00 gives 1440; end 23:59 gives 422 NOT_INCREMENT | Unit |
| LOG-S18 | Given a log with same task, date, minutes, when posting again, then 409 duplicate warning; acked then 201 | Unit |
| LOG-S19 | Given the assignee's task is TODO and autoStartTask is true, when the first log is saved, then task is IN_PROGRESS with a history row; a non-assignee member leaves it TODO | Integration |
| LOG-S20 | Given a deactivated category or activity type, when selected, then 422 CATEGORY_INACTIVE / ACTIVITY_TYPE_INACTIVE; existing old logs still render | Unit |
| LOG-S21 | Given the week timesheet is SUBMITTED or APPROVED, when logging in it, then 422 WORKLOG_PERIOD_LOCKED; when RETURNED and older than the edit window, then 201 | Integration |
| LOG-S22 | Given a caller without worklogs.create (REV, ADM), when posting, then 403 FORBIDDEN and no row | Integration |
| LOG-S23 | Given a successful create, then one audit row with actor, entity WorkLog, null old value and full new value | Integration |
| LOG-S24 | Given DST spring-forward day (02:00 to 03:00 skipped), when 01:30-03:30 then minutes=60; start 02:30 then 422 WORKLOG_INVALID_LOCAL_TIME | Unit |
| LOG-S25 | Given an event-backed activity type, when logging it manually, then 422 WORKLOG_ACTIVITY_REQUIRES_EVENT | Unit |
| LOG-S26 | Given 1380 logged and two parallel requests of 60 each, then exactly one succeeds and one gets 422 DAILY_LIMIT_EXCEEDED | Integration |
| LOG-S27 | Given actual 1190 of estimate 1000 min (above 120%), when a log pushes actual to 1250, then task isOverrun=true and one manager notification; a further log sends no second notification | Integration |
| LOG-S28 | Given the form, when the user types "1h 30m", "90" or "1.5" into DurationInput, then 90 minutes is submitted; warning response opens WarningAckDialog and resubmits with acks | Component |
| LOG-S29 | Given three tasks in two projects, when the developer adds three logs, then the day total chip updates and per-project split is correct | E2E |

---

## LOG-02: Day view: edit and soft-delete within the edit window

**Purpose.** Let a developer correct or remove their own logs of a day while the edit window is open, keeping an audit trail.

**Actors and permissions.** `worklogs.edit` (DEV, self, within window) for edit and delete. `worklogs.view` to list: self (DEV), team (MGR), all (ADM, REV). Others' logs are read-only.

**Wireframe: Day view** (lower half of `/logs`; wireframed with LOG-01 header)

```text
| [DataTable] Logs for Mon 09 Dec 2026                                  Filter: [All v]   |
| Time        | Target                | Category    | Description        | Min | Src | Act  |
| 09:00-10:30 | PRJ-12 Fix rounding   | Bug fixing  | Reproduced bug     |  90 | MAN | [E][D]|
| -           | Self-learning         | Learning    | Read EF docs       |  60 | MAN | [E][D]|
| -           | Learn&Code: Clean Arch| Learn&Code  | (event log)        | 120 | EVT | lock |
| Totals: Task 90 | Activity 180 | Day 270 / expected 480          [StatusBadge: PARTIAL]  |
+-----------------------------------------------------------------------------------------+
| Edit modal: same fields as LOG-01 + [Save] [Cancel]; stale: "Changed elsewhere" [Reload]|
| [ConfirmDialog] Delete this log? "It can be restored by an administrator only."          |
| Row shows lock icon + tooltip when: outside window | week locked | event log locked       |
```

**Flow**

```mermaid
flowchart TD
  A[Open day] --> B[GET logs for date]
  B --> C{User edits or deletes}
  C -- edit --> D[PUT with rowVersion]
  D --> E{Owner? window open? week unlocked? not event-locked?}
  E -- no --> X[403/422 error code]
  E -- yes --> F{rowVersion matches?}
  F -- no --> Y[409 CONCURRENCY_CONFLICT, show current]
  F -- yes --> G[Re-run LOG-01 chain excluding this row, save, audit old and new]
  C -- delete --> H[ConfirmDialog] --> I[DELETE with rowVersion]
  I --> E
  I -- ok --> J[Set deletedAt, deletedBy, audit, recalc totals]
```

**Business rules and validations**
1. Only the owner edits or deletes (`WORKLOG_NOT_OWNER`, 403). Managers and admins cannot edit (the catalog gives `worklogs.edit` to DEV only).
2. Window rule uses the log's current `workDate`: `workDate >= today - editWindowDays`, else `WORKLOG_EDIT_WINDOW_EXPIRED`. Moving a log to another date applies the window and all LOG-01 rules to the new date. Bypass per Contract (b).
3. Edit re-runs the full LOG-01 chain with this log excluded from daily total, overlap and duplicate checks.
4. `targetType` and target cannot change by edit (delete and re-add); `WORKLOG_TARGET_IMMUTABLE`. Category, description, outcome, minutes, times, date, flags can change.
5. Source EVENT logs: minutes and date are immutable by the developer. They can edit description and outcome note unless the session attendance is locked by the organizer (`WORKLOG_EVENT_LOG_LOCKED`).
6. Delete is soft: `deletedAt`, `deletedBy`; hidden from totals and lists; audit row keeps old values. Deleting twice returns `WORKLOG_NOT_FOUND` (404).
7. Locked week: `WORKLOG_PERIOD_LOCKED`.
8. Stale `rowVersion`: `CONCURRENCY_CONFLICT`.
9. Editing a log on a CANCELLED/COMPLETED task: allowed only if the edit does not increase minutes or change the date (corrections of old data); else `WORKLOG_TASK_CLOSED`.
10. Task actual totals and day status are recomputed in the same transaction; an overrun flag is not cleared automatically.

**UI states.** Loading: table skeleton. Empty: `[EmptyState]` with Add button. Error: retry banner. Forbidden: edit icons hidden through `[PermissionGate]`, locked rows show reason tooltip. Stale/conflict: dialog "This log was changed. Reload / Overwrite" (overwrite re-sends with the new rowVersion after the user re-confirms).

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/worklogs?from=&to=&employeeId=&page= | worklogs.view | range (max 92 days) | paged logs + totals | `RANGE_TOO_LARGE`, `FORBIDDEN` |
| PUT | /api/v1/worklogs/{id} | worklogs.edit | editable fields, rowVersion, acks | 200 log | `WORKLOG_NOT_OWNER`, `WORKLOG_EDIT_WINDOW_EXPIRED`, `WORKLOG_PERIOD_LOCKED`, `WORKLOG_EVENT_LOG_LOCKED`, `CONCURRENCY_CONFLICT`, LOG-01 codes |
| DELETE | /api/v1/worklogs/{id}?rowVersion= | worklogs.edit | rowVersion | 204 | same as above, `WORKLOG_NOT_FOUND` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S30 | Given own log 3 days old, when minutes 60 to 120, then 200, totals updated, audit has old 60 and new 120 | Integration |
| LOG-S31 | Given own log dated today-8, when editing or deleting, then 422 WORKLOG_EDIT_WINDOW_EXPIRED; dated today-7 then allowed | Unit |
| LOG-S32 | Given another employee's log, when a DEV or MGR edits it, then 403 WORKLOG_NOT_OWNER | Integration |
| LOG-S33 | Given an edit that raises the day to 1445 min, when saved, then 422 WORKLOG_DAILY_LIMIT_EXCEEDED and the old row is unchanged | Unit |
| LOG-S34 | Given the edited log moves date to a future day, then 422 WORKLOG_FUTURE_DATE | Unit |
| LOG-S35 | Given the edit keeps its own time slot, then no self-overlap or self-duplicate is reported | Unit |
| LOG-S36 | Given an attempt to change taskId, then 422 WORKLOG_TARGET_IMMUTABLE | Unit |
| LOG-S37 | Given an EVENT log, when developer changes minutes then 422 WORKLOG_EVENT_LOG_LOCKED if attendance is locked, else 422 on minutes (immutable); description edit allowed when unlocked | Integration |
| LOG-S38 | Given a delete, then row has deletedAt/deletedBy, is absent from list and totals, audit holds old values | Integration |
| LOG-S39 | Given an already deleted log, when deleting again, then 404 WORKLOG_NOT_FOUND | Integration |
| LOG-S40 | Given two tabs with the same rowVersion, when both save, then second gets 409 CONCURRENCY_CONFLICT with current data | Integration |
| LOG-S41 | Given the week is APPROVED, when editing or deleting, then 422 WORKLOG_PERIOD_LOCKED; after unlock it succeeds even if older than the window | Integration |
| LOG-S42 | Given task now COMPLETED, when increasing minutes then 422 WORKLOG_TASK_CLOSED; when only changing description then 200 | Integration |
| LOG-S43 | Given a locked-looking row, when rendered, then edit/delete are disabled with the reason tooltip (window, week lock, event lock) | Component |
| LOG-S44 | Given a conflict response, when shown, then dialog offers Reload and Overwrite and Overwrite re-sends with the new rowVersion | Component |
| LOG-S45 | Given a developer deletes a log by mistake, then an administrator can see it in the audit viewer with before values (soft-delete trail, scenario 84) | E2E |

---

## LOG-03: Weekly grid entry (tasks x days)

**Purpose.** Enter a whole week quickly in a grid of rows (tasks or activities) by days, with live totals against expected hours.

**Actors and permissions.** `worklogs.create` and `worklogs.edit` (DEV self; MGR can create). Viewing totals `worklogs.view` self.

**Wireframe: Weekly grid (`/logs/week`)**

```text
| [PageHeader] Week 07 Dec - 13 Dec 2026      < prev  [DatePicker week]  next >   [Save] |
| [WeekGrid]                                                                              |
| Target (task/activity)   | Mon 07 | Tue 08 | Wed 09 | Thu 10 | Fri 11 | Sat 12 | Sun 13 | Row |
| PRJ-12 Fix rounding      | 4h 00  | 2h 00  |  --    | 1h 30  |  --    |  X     |  X     | 7h30|
| PRJ-20 Add export        | 2h 00  | 4h 00  | 3h 00  | [multi]| 8h 00  |  X     |  X     |17h  |
| Activity: Stand-up       | 0h 30  | 0h 30  | 0h 30  | 0h 30  | 0h 30  |  X     |  X     | 2h30|
| [+ Add row: task / activity]                                                            |
| Day total                | 6h 30  | 6h 30  | 3h 30  | 2h 00  | 8h 30  | 0h     | 0h     |     |
| Expected (LVE-05)        | 8h 00  | 8h 00  | 8h 00  | 8h 00  | HOL    | WK-OFF | WK-OFF |     |
| Badges: Wed 09 [Half-day leave]  Fri 11 [Holiday]   cell X = disabled (non-working)     |
| [multi] = several logs in that cell: read-only sum, click opens Day view                |
| Footer: Unsaved changes (3) [Discard] [Save week]   Status banner if week is locked      |
```

**Flow**

```mermaid
sequenceDiagram
  participant U as Developer
  participant FE as WeekGrid
  participant API as WorkLogsController
  participant S as WorkLogService
  U->>FE: edit cells
  FE->>FE: client-side sum, highlight over 10h / over 24h
  U->>FE: Save week
  FE->>API: PUT /worklogs/week/{weekStart} (changed cells only, rowVersions)
  API->>S: validate whole batch (daily totals across batch, rule chain per cell)
  alt any cell invalid
    S-->>FE: 422 cellErrors[] (row, date, code), nothing saved
  else warnings not acked
    S-->>FE: 409 WARNINGS_REQUIRE_ACK per cell
  else ok
    S-->>FE: 200 saved logs + new rowVersions + day totals
  end
```

**Business rules and validations**
1. A grid cell maps to one log for (target, date, source GRID or MANUAL, no start/end). A cell holding more than one log, or a log with start/end, is read-only (`[multi]`).
2. Save is atomic: either every changed cell passes the LOG-01 chain or nothing is stored. Errors list `cellErrors[{rowKey,date,code}]`.
3. Daily limits are evaluated on the sum after applying the whole batch (cells in the same column compete), `WORKLOG_DAILY_LIMIT_EXCEEDED`; the 10h warning is per day and acked once per day.
4. Empty or 0 cell with an existing log deletes it (soft, audited); a new non-zero cell creates it; a changed cell edits it using its `rowVersion`.
5. Non-working days (weekly off, holiday, full-day leave) are disabled. A weekly-off or holiday cell becomes editable only after ticking "working holiday" for that column and entering a reason; full-day leave stays disabled.
6. Past-window days and locked weeks are read-only columns. Future columns are disabled.
7. Week start comes from `week.start`; the week key is the `weekStart` date (not an ISO week number), so Dec 29 to Jan 4 works. A week that spans two months or two years is one grid.
8. Rows are the employee's tasks (assigned, plus tasks they logged in the visible week) and activity types they added. Closed tasks appear read-only if they have logs, and cannot be added.
9. Category per row defaults from task or activity type; changing it is only in Day view.
10. Duplicate warning applies when a cell equals an existing log of the same target on another source; row key uniqueness prevents two rows for the same target (`WORKLOG_GRID_DUPLICATE_ROW`).
11. Expected row and badges come from LVE-05 for the whole week in one call.

**UI states.** Loading: grid skeleton. Empty: only the add-row control and "No rows yet. Add a task or activity" `[EmptyState]`. Error: save failure keeps edits and highlights cells. Forbidden: grid read-only without `worklogs.create`. Stale: a cell whose rowVersion changed shows conflict marker and the batch is rejected with 409 listing cells.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/worklogs/week/{weekStart} | worklogs.view | weekStart | rows, cells, day totals, expected, locks | `WORKLOG_INVALID_WEEK_START` |
| PUT | /api/v1/worklogs/week/{weekStart} | worklogs.create | changed cells with rowVersion, acks | 200 saved grid | `WORKLOG_GRID_INVALID` (cellErrors), `WORKLOG_GRID_DUPLICATE_ROW`, `CONCURRENCY_CONFLICT`, LOG-01 codes |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S46 | Given an empty week, when 5 cells are filled and saved, then 5 logs exist with source GRID and totals match | Integration |
| LOG-S47 | Given one invalid cell among five, when saved, then 422 with cellErrors and zero rows written | Integration |
| LOG-S48 | Given two rows both adding 13h on Tuesday, when saved, then batch total 26h is rejected WORKLOG_DAILY_LIMIT_EXCEEDED for that column | Unit |
| LOG-S49 | Given a cell cleared, when saved, then the existing log is soft-deleted and audited | Integration |
| LOG-S50 | Given a holiday column, when not flagged, then the cell is disabled; when flagged with reason then logs are saved compOffEligible | Component |
| LOG-S51 | Given approved full-day leave on Wed, when rendered, then Wed is disabled and server rejects a crafted request with WORKLOG_ON_LEAVE_DAY | Integration |
| LOG-S52 | Given half-day leave on Wed, when rendered, then expected shows 4h and cells are editable | Component |
| LOG-S53 | Given week 28 Dec 2026 to 3 Jan 2027, when loaded, then one grid with weekStart 2026-12-28 and correct year-end totals | Unit |
| LOG-S54 | Given a cell with two logs or a timed log, when rendered, then it is read-only [multi] with link to Day view | Component |
| LOG-S55 | Given the week SUBMITTED, when opened, then all cells are read-only with a lock banner and PUT returns WORKLOG_PERIOD_LOCKED | Integration |
| LOG-S56 | Given a cell edited elsewhere (stale rowVersion), when saved, then 409 CONCURRENCY_CONFLICT lists the cell and no cell is saved | Integration |
| LOG-S57 | Given weekStart that is not the configured week start, then 422 WORKLOG_INVALID_WEEK_START | Unit |
| LOG-S58 | Given a day exceeds 10h in the grid, when saving, then one ack covers that day and the saved response records the warning | Integration |
| LOG-S59 | Given typing in cells, when values change, then row, day and week totals and the over-limit highlight update without a server call | Component |
| LOG-S60 | Given a developer fills the full week and saves, then totals equal expected and status is COMPLETE on the dashboard | E2E |

---

## LOG-04: Copy previous day or week (P2)

**Purpose.** Pre-fill a day or week from an earlier one to avoid retyping repeating work, with a preview before anything is written.

**Actors and permissions.** `worklogs.create` (DEV, MGR), self.

**Wireframe: Copy dialog** (opened from `Copy v` in the My Day header)

```text
+--------------------------------- [ConfirmDialog] Copy logs ------------------------------+
| Copy ( ) Previous day   ( ) Previous week        Source: [DatePicker 2026-12-08]          |
| Target: [DatePicker 2026-12-09]   (week: target week starting 2026-12-14)                 |
| [DataTable] Preview                                                                        |
| [x] | Target date | Task/Activity       | Min | Result                                       |
| [x] | 09 Dec      | PRJ-12 Fix rounding |  90 | OK                                           |
| [ ] | 09 Dec      | PRJ-09 Old task     |  60 | SKIP: WORKLOG_TASK_CLOSED                    |
| [ ] | 09 Dec      | Stand-up            |  30 | SKIP: duplicate exists                       |
| Day total after copy: 8h 30m  (warning > 10h shown in amber)       [Cancel] [Copy 1 log]  |
+--------------------------------------------------------------------------------------------+
```

**Flow**

```mermaid
flowchart TD
  A[Pick source and target] --> B[POST copy/preview]
  B --> C[Server evaluates each source log through LOG-01 chain in dry-run]
  C --> D[Preview rows: OK or SKIP with code]
  D --> E{User confirms with Idempotency-Key}
  E --> F[POST copy/apply]
  F --> G{Key already used?}
  G -- yes --> H[Return the stored result, write nothing]
  G -- no --> I[Create OK rows in one tx, source COPY]
  I --> J[201 created[] and skipped[]]
```

**Business rules and validations**
1. Copyable: MANUAL, GRID, TEMPLATE logs. Never copied: EVENT logs, TIMER logs, logs flagged working-holiday, outcome notes (outcome is per day), start/end times (copied as minutes only to avoid overlap).
2. "Previous day" default source is the nearest earlier working day (per LVE-05) that has logs, searched up to 14 days back; none gives `WORKLOG_COPY_NO_SOURCE`.
3. Week copy maps by weekday offset from source week to target week; target days that are non-working are skipped with `WORKLOG_NON_WORKING_DAY`.
4. Each candidate passes the LOG-01 chain in dry-run. Failing candidates are skipped, never silently altered. Closed task, inactive category, locked or out-of-window dates, daily limit are the common skips.
5. Candidate equal to an existing log (same target, date, minutes) is skipped as `WORKLOG_DUPLICATE_SUSPECTED` (not a warning here).
6. Source and target must differ (`WORKLOG_COPY_SAME_DATE`); target not in the future and inside the window.
7. Apply is idempotent per `Idempotency-Key` (24 h retention). Applying creates only rows still valid at apply time (state may have changed since preview) and returns what was skipped.
8. Total after copy above the warn threshold is flagged in preview; apply needs ack for it.
9. Copy only the caller's own logs; `employeeId` is not a parameter.

**UI states.** Loading: preview spinner. Empty: "Nothing to copy from 08 Dec" `[EmptyState]`. Error: apply failure keeps dialog open. Forbidden: menu hidden for users without `worklogs.create`. Stale: apply returns skipped rows that preview showed OK; dialog shows result summary.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/worklogs/copy/preview | worklogs.create | mode DAY/WEEK, sourceDate, targetDate | rows with result codes | `WORKLOG_COPY_NO_SOURCE`, `WORKLOG_COPY_SAME_DATE` |
| POST | /api/v1/worklogs/copy | worklogs.create | same + selected row ids, Idempotency-Key, acks | 201 created[], skipped[] | `IDEMPOTENCY_KEY_REQUIRED`, `WARNINGS_REQUIRE_ACK` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S61 | Given yesterday has 3 logs, when copying to today, then 3 logs created with source COPY, same minutes, no outcome note | Integration |
| LOG-S62 | Given yesterday was Friday and today Monday, when previous day is chosen, then source is Friday (nearest working day with logs) | Unit |
| LOG-S63 | Given a source task now COMPLETED, when previewing, then that row is SKIP WORKLOG_TASK_CLOSED and the rest copy | Integration |
| LOG-S64 | Given EVENT and timer logs in the source, when copying, then they are excluded | Unit |
| LOG-S65 | Given the same apply request sent twice with one Idempotency-Key, then the second returns the same body and no extra rows | Integration |
| LOG-S66 | Given the target already has an identical log, when copying, then it is skipped as duplicate | Unit |
| LOG-S67 | Given a week copy and the target week has a holiday on Fri, when applied, then Friday rows are skipped | Integration |
| LOG-S68 | Given copying would raise a day to 11h, when applied without ack, then 409; with ack the rows are created | Integration |
| LOG-S69 | Given source equals target or a future target, then 422 WORKLOG_COPY_SAME_DATE or WORKLOG_FUTURE_DATE | Unit |
| LOG-S70 | Given state changed between preview and apply (week got locked), when applied, then nothing is created for that week and skipped[] carries WORKLOG_PERIOD_LOCKED | Integration |
| LOG-S71 | Given the dialog, when rows are unticked, then the button label count and day total update | Component |
| LOG-S72 | Given no source logs, when previewing, then 422 WORKLOG_COPY_NO_SOURCE and the empty state shows | Component |

---

## LOG-05: Recurring meeting templates (P2)

**Purpose.** Let developers (and HR for shared templates) define recurring meetings like stand-up, planning and retro so a day or week is filled with one click.

**Actors and permissions.** `worklogs.create` to create personal templates and to apply templates (DEV, MGR). Shared templates are managed by ADM. The catalog has no permission code for shared-template management: assumed `activitytypes.manage` (ADM) until a dedicated code is added (see report).

**Wireframe: Templates (`/logs` > "Templates" drawer)**

```text
| [PageHeader] Meeting templates                          [+ New template]                |
| [DataTable]                                                                              |
| Name        | Scope    | Activity type | Min | Days        | Start | Active | Actions    |
| Stand-up    | Shared   | Meeting       | 15  | Mon-Fri     | 10:00 | [x]    | [Add today]|
| Sprint plan | Shared   | Meeting       | 120 | Mon (alt wk)| 10:30 | [x]    | [Add today]|
| 1:1 manager | Personal | Meeting       | 30  | Thu         | -     | [x]    | [E][D]     |
| [Apply selected to: ( ) today ( ) this week ]        [Cancel] [Apply 4 templates]        |
| Form: Name* [FormField] Type* [Activity v] Minutes* [DurationInput] Days [chips]          |
|       Start time [time] Scope (Personal | Shared [PermissionGate: shared]) Active [x]    |
```

**Flow**

```mermaid
sequenceDiagram
  participant U as Developer
  participant API as TemplatesController
  participant S as WorkLogService
  U->>API: POST /worklog-templates/apply {templateIds, date or week}
  loop each template and each matching day
    API->>S: create log source TEMPLATE (dedupe key template+employee+date)
    alt exists
      S-->>API: skipped ALREADY_APPLIED
    else rule failure
      S-->>API: skipped with rule code
    else ok
      S-->>API: created
    end
  end
  API-->>U: created[], skipped[]
```

**Business rules and validations**
1. Template: name 2..80 (unique per scope and owner, `TEMPLATE_NAME_DUPLICATE`), active activity type, minutes by LOG-01 rules, `daysOfWeek` non-empty bitmask, optional `startTime` (then end derived), optional `weekPattern` EVERY or ALTERNATE (anchor date stored).
2. Templates are applied by explicit user action (preview of matching days, then apply). There is no silent auto-creation, so a developer always reviews the time.
3. Applying is idempotent: unique key (templateId, employeeId, workDate) on non-deleted logs; re-applying skips with `TEMPLATE_ALREADY_APPLIED`.
4. Each created log passes the LOG-01 chain; failures are skipped with the code (leave, holiday, locked, limit, overlap).
5. Only days matching `daysOfWeek` and the week pattern are proposed; non-working days are never proposed.
6. Shared templates are visible to all, cannot be edited by non-managers (`TEMPLATE_SHARED_READONLY`). Developers can hide a shared one for themselves.
7. Editing or deactivating a template never changes logs already created. Deleting is soft.
8. Event-backed activity types cannot be used (`WORKLOG_ACTIVITY_REQUIRES_EVENT`).
9. A developer sees only own personal templates plus active shared ones.

**UI states.** Loading skeleton. Empty: "No templates yet" with New button. Error banner. Forbidden: Shared scope option hidden by `[PermissionGate]`. Stale: edit conflict `CONCURRENCY_CONFLICT`.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/worklog-templates | worklogs.create | none | personal + shared | none |
| POST | /api/v1/worklog-templates | worklogs.create (shared: activitytypes.manage) | template fields | 201 | `TEMPLATE_NAME_DUPLICATE`, `ACTIVITY_TYPE_INACTIVE` |
| PUT / DELETE | /api/v1/worklog-templates/{id} | owner or activitytypes.manage | fields, rowVersion | 200 / 204 | `TEMPLATE_SHARED_READONLY`, `CONCURRENCY_CONFLICT` |
| POST | /api/v1/worklog-templates/apply | worklogs.create | templateIds, date or weekStart, acks | created[], skipped[] | `WARNINGS_REQUIRE_ACK` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S73 | Given a shared Mon-Fri stand-up, when applying to a week, then 5 logs of 15 min are created (non-working days skipped) | Integration |
| LOG-S74 | Given the template was applied today, when applied again, then skipped TEMPLATE_ALREADY_APPLIED and no new row | Integration |
| LOG-S75 | Given a day with approved full-day leave, when applying, then that day is skipped with WORKLOG_ON_LEAVE_DAY | Integration |
| LOG-S76 | Given a developer without activitytypes.manage, when creating a Shared template, then 403 | Integration |
| LOG-S77 | Given a template with startTime overlapping an existing timed log, when applied, then skipped WORKLOG_TIME_OVERLAP | Unit |
| LOG-S78 | Given an alternate-week template with anchor, when applying across 3 weeks, then only weeks 1 and 3 match | Unit |
| LOG-S79 | Given a shared template edited after logs exist, then old logs keep their minutes | Integration |
| LOG-S80 | Given a duplicate template name in the same scope, then 422 TEMPLATE_NAME_DUPLICATE | Unit |
| LOG-S81 | Given the Templates drawer, when ticking items and applying, then the result toast lists created and skipped counts | Component |

---

## LOG-06: Start/stop timer (P3)

**Purpose.** Track time live from a running timer and turn it into a log on stop.

**Actors and permissions.** `worklogs.create` (self).

**Wireframe: Timer widget** (header of `/logs`)

```text
| Timer: [ Task: PRJ-12 Fix rounding v ]  00:42:17  [|| Pause?no]  [ Stop and log ] [Discard] |
| Idle:  [ Task/Activity v ] [Category v] [ > Start ]     Banner: "Timer from yesterday needs review" |
```

**Flow**

```mermaid
flowchart TD
  A[Start] --> B{Running timer exists?}
  B -- yes --> E[409 TIMER_ALREADY_RUNNING]
  B -- no --> C[Store startedAt UTC, target]
  C --> D[Stop]
  D --> F[Elapsed = now - startedAt, split at local midnight]
  F --> G[Round up to increment, min one increment]
  G --> H[LOG-01 chain per piece]
  H -- fail --> I[Timer kept in STOPPED_PENDING with errors, user fixes]
  H -- ok --> J[Create logs source TIMER, delete timer]
```

**Business rules and validations**
1. One running timer per employee (`TIMER_ALREADY_RUNNING`); start requires the same target access rules as LOG-01 (task open, accessible).
2. Elapsed time uses UTC instants, so DST days are correct.
3. Minutes = elapsed rounded up to the increment, at least one increment; elapsed under 60 s is discarded (`TIMER_TOO_SHORT`).
4. A timer crossing local midnight is split into one log per work date; each piece passes the full chain (the earlier date may be outside the window or locked; then it is held for review).
5. Timer older than `timer.maxHours` (12) is flagged `NEEDS_REVIEW` by a job; the user chooses the end time within the allowed maximum or discards. No automatic logging.
6. Stop with a future end is impossible (server clock). The client clock is never trusted.
7. Only the owner can stop or discard (`TIMER_NOT_OWNER`).

**UI states.** Loading, idle, running (ticking from server startedAt, so a second tab shows the same), error on stop with preserved timer, forbidden hides widget, stale: stop in tab B after tab A stopped gives `TIMER_NOT_RUNNING`.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/timers | worklogs.create | target, categoryId | 201 timer | `TIMER_ALREADY_RUNNING`, access codes |
| GET | /api/v1/timers/current | worklogs.create | none | timer or 204 | none |
| POST | /api/v1/timers/current/stop | worklogs.create | description, optional endAt | 201 logs[] | `TIMER_NOT_RUNNING`, `TIMER_TOO_SHORT`, LOG-01 codes |
| DELETE | /api/v1/timers/current | worklogs.create | none | 204 | `TIMER_NOT_RUNNING` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S82 | Given no timer, when started then stopped after 42 min, then one log of 45 min (increment 5, rounded up) with source TIMER | Integration |
| LOG-S83 | Given a running timer, when starting another, then 409 TIMER_ALREADY_RUNNING | Integration |
| LOG-S84 | Given a timer started 23:30 and stopped 00:40 local, then two logs 30 and 40 min on two dates | Unit |
| LOG-S85 | Given a stop under 60 s, then TIMER_TOO_SHORT and no log | Unit |
| LOG-S86 | Given a timer running 14 h, then the job flags NEEDS_REVIEW and stop requires an explicit end within the maximum | Integration |
| LOG-S87 | Given stop would exceed the daily limit, then the timer stays pending with WORKLOG_DAILY_LIMIT_EXCEEDED and nothing is lost | Integration |
| LOG-S88 | Given a timer over a DST change, then minutes follow elapsed real time | Unit |
| LOG-S89 | Given two tabs, when stopped in the first, then the second shows idle after refetch and its stop returns TIMER_NOT_RUNNING | Component |

---

## LOG-07: Missing-log indicators and reminders

**Purpose.** Show which working days have no or too little time logged, remind developers, and give managers a team view.

**Actors and permissions.** `worklogs.view`: self (DEV: own indicators), team (MGR: team list), all (ADM, REV read-only list). Reminder delivery uses `notifications.view` inbox plus email (NTF-02).

**Wireframe: indicators on My Day and Manager list (`/logs/missing`)**

```text
| Week strip (My Day):  Mon [OK 8h] Tue [PARTIAL 5h/8h] Wed [MISSING 0/8h] Thu [LEAVE] Fri [HOL] |
| [PageHeader] Missing logs - Team          Range [DatePicker 7d v]  Team [v]  [x] Hide complete|
| [DataTable]                                                                                      |
| Employee   | Days missing | Days partial | Logged / Expected | Last log | Action               |
| A. Rao     | 2 (Tue, Wed) | 1            | 14h / 24h         | 09 Dec   | [Send reminder]      |
| [EmptyState] "Everyone is up to date" | Forbidden: list needs worklogs.view team or all     |
```

**Flow**

```mermaid
flowchart TD
  J[Hourly job per office time zone] --> A{Local time >= reminders.dailyLocalTime and not yet reminded today}
  A -- no --> Z[skip]
  A -- yes --> B[For each active employee in zone]
  B --> C{Working day? expected > 0 via LVE-05}
  C -- no --> Z
  C -- yes --> D{Logged >= expected?}
  D -- yes --> Z
  D -- no --> E{Week locked?}
  E -- yes --> Z
  E -- no --> F[Insert reminder with dedupe key employee+date]
  F --> G[Outbox: in-app + email]
```

**Business rules and validations**
1. Day status: `NOT_APPLICABLE` (expected 0), `MISSING` (logged 0, expected > 0), `PARTIAL` (0 < logged < expected), `COMPLETE` (logged >= expected), `IN_PROGRESS` (today before the reminder time). Counted logged minutes include only logs that count as work (task logs and activity types with CountsAsWork).
2. Day statuses use expected minutes from LVE-05 (so half-day leave expects 4h; holidays, week-offs, joined-after or left-before days are NOT_APPLICABLE).
3. Missing days are evaluated up to yesterday, and today after the reminder time.
4. Reminder job: one reminder per employee per date (unique dedupe key) even if the job runs several times or on two nodes (distributed lock). Skipped for inactive employees, locked weeks and days that are not missing at run time.
5. Manager sends a manual reminder at most once per employee per day (`REMINDER_ALREADY_SENT`); only for employees in their team scope.
6. Range max 92 days (`RANGE_TOO_LARGE`).
7. The list never exposes minutes of other teams (`FORBIDDEN` for out-of-scope `employeeId`).
8. Computing a week must use a single bulk query, not one call per day (performance rule).

**UI states.** Loading skeleton. Empty. Error. Forbidden 403 page. Stale: reminder button disabled after send.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/worklogs/day-status?from=&to= | worklogs.view | range | per-day status for caller | `RANGE_TOO_LARGE` |
| GET | /api/v1/worklogs/missing?from=&to=&teamId= | worklogs.view (team/all) | range, team | per employee counts | `FORBIDDEN`, `RANGE_TOO_LARGE` |
| POST | /api/v1/worklogs/missing/{employeeId}/remind | worklogs.view (team) | date | 202 | `REMINDER_ALREADY_SENT`, `FORBIDDEN` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S90 | Given an 8h expected day with 0, 300, 480 logged, then statuses MISSING, PARTIAL, COMPLETE | Unit |
| LOG-S91 | Given a half-day leave and 240 logged, then COMPLETE | Unit |
| LOG-S92 | Given a holiday, weekly off or full leave, then NOT_APPLICABLE and no reminder | Unit |
| LOG-S93 | Given a joiner starting Wednesday, then Mon and Tue are NOT_APPLICABLE | Unit |
| LOG-S94 | Given the reminder job runs twice or on two nodes, then one reminder per employee per date | Integration |
| LOG-S95 | Given employees in Tokyo and New York, then each is reminded at 17:30 of their own zone | Unit |
| LOG-S96 | Given a locked week or deactivated employee, then no reminder | Integration |
| LOG-S97 | Given a manager, when listing, then only team members appear; a request for another team's employee returns 403 | Integration |
| LOG-S98 | Given a manager reminds twice the same day, then second returns 409 REMINDER_ALREADY_SENT | Integration |
| LOG-S99 | Given only non-CountsAsWork activity logged, then the day stays MISSING for expected hours | Unit |
| LOG-S100 | Given a range of 93 days, then 422 RANGE_TOO_LARGE | Unit |
| LOG-S101 | Given the week strip, when a MISSING chip is clicked, then My Day opens on that date | Component |
| LOG-S102 | Given all team days complete, then the list shows the empty state and the hide-complete toggle works | Component |

---

## LOG-08: Weekend/holiday work flagging and comp-off eligibility (P2)

**Purpose.** Make work on weekly offs and holidays visible, reviewable by the manager and marked eligible for comp-off (earning itself is LVE-06).

**Actors and permissions.** Developer flags via `worklogs.create` (LOG-01). Manager reviews with `leaves.approve` (team) as the nearest catalog code (no dedicated permission exists; see report). `worklogs.view` for the list (self, team, all).

**Wireframe: Working-holiday review (`/logs/working-holidays`)**

```text
| [PageHeader] Weekend / holiday work       Status [Pending v] Range [..]  Employee [v]     |
| [DataTable]                                                                               |
| Date       | Day type | Employee | Minutes | Reason                 | Status   | Action     |
| 14 Dec Sat | WEEK-OFF | A. Rao   | 300     | Release deadline       | PENDING  | [Confirm] [Reject] |
| 25 Dec Thu | HOLIDAY  | B. Nair  | 480     | Prod incident          | CONFIRMED| comp-off 1.0 day  |
| [Reject] opens [ConfirmDialog] with required comment. Developer sees own list read-only.   |
```

**Flow**

```mermaid
sequenceDiagram
  participant D as Developer
  participant L as WorkLogService
  participant M as Manager
  participant C as CompOffService (LVE-06)
  D->>L: create log isWorkingHoliday + reason
  L-->>D: 201 compOffEligible=true, review PENDING
  L->>M: notify (outbox)
  M->>L: PATCH review CONFIRMED or REJECTED with comment
  alt CONFIRMED
    L->>C: raise WorkingHolidayConfirmed (idempotent by logId)
  else REJECTED
    L-->>D: notify, log stays but compOffEligible=false
  end
```

**Business rules and validations**
1. Review states: `PENDING`, `CONFIRMED`, `REJECTED`; set only by a manager with team scope over the employee (`WORKING_HOLIDAY_NOT_IN_SCOPE`). Manager cannot review own logs (`WORKING_HOLIDAY_SELF_REVIEW`).
2. Daily total for the date (all flagged logs of that date) determines eligibility size using thresholds `compoff.halfDayMinMinutes` (240) and `compoff.fullDayMinMinutes` (480); below half-day threshold: `compOffEligible=false`, still flagged.
3. Rejecting needs a comment (`REVIEW_COMMENT_REQUIRED`). Re-review of a decided log is only allowed by changing CONFIRMED to REJECTED before comp-off is used (`WORKING_HOLIDAY_ALREADY_USED`).
4. Deleting or editing a flagged log (LOG-02) re-evaluates thresholds; a CONFIRMED log whose minutes fall below the threshold returns to PENDING.
5. Locked weeks: review still possible (it changes no hours), edits to the log are not.
6. A weekly off that is an employee's own working day under their office calendar is not flagged at all (the day is normal).
7. Review events are audited with old and new status.

**UI states.** Loading, Empty ("No weekend or holiday work"), Error, Forbidden (manager actions in `[PermissionGate]`), Stale: reviewing an already decided row gives 409 `CONCURRENCY_CONFLICT`.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/worklogs/working-holidays?status=&from=&to= | worklogs.view | filters | paged flagged logs | `RANGE_TOO_LARGE` |
| PATCH | /api/v1/worklogs/{id}/working-holiday-review | leaves.approve (team) | decision, comment, rowVersion | 200 | `WORKING_HOLIDAY_NOT_IN_SCOPE`, `WORKING_HOLIDAY_SELF_REVIEW`, `REVIEW_COMMENT_REQUIRED`, `WORKING_HOLIDAY_ALREADY_USED`, `CONCURRENCY_CONFLICT` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LOG-S103 | Given 300 min flagged on a Saturday, then compOffEligible=true (half day) and review PENDING | Integration |
| LOG-S104 | Given 120 min flagged, then flagged but compOffEligible=false | Unit |
| LOG-S105 | Given a team manager confirms, then status CONFIRMED, audit row, and WorkingHolidayConfirmed raised once | Integration |
| LOG-S106 | Given a manager of another team reviews, then 403 WORKING_HOLIDAY_NOT_IN_SCOPE | Integration |
| LOG-S107 | Given a manager reviews their own flagged log, then 422 WORKING_HOLIDAY_SELF_REVIEW | Unit |
| LOG-S108 | Given reject without comment, then 422 REVIEW_COMMENT_REQUIRED | Unit |
| LOG-S109 | Given CONFIRMED log whose minutes are edited to 100, then status returns to PENDING and eligibility false | Integration |
| LOG-S110 | Given a confirmed log whose comp-off is already used, when rejected, then 409 WORKING_HOLIDAY_ALREADY_USED | Integration |
| LOG-S111 | Given the review list, when empty, then the empty state shows and filters persist | Component |
