# RPT: Reports (RPT-01 .. RPT-07)

Reports are where wrong arithmetic becomes wrong performance reviews. This file therefore starts with a **metric dictionary** that every report shares; each report then only says which metrics it shows and how it is scoped.

## 0. Shared definitions

### 0.1 Units, rounding, time
1. All durations are stored and computed as **integer minutes**. Hours appear only in DTOs/UI as `minutes / 60`, rounded to **2 decimals, `MidpointRounding.AwayFromZero`**, at the last step. Percentages are computed from raw minute sums and rounded to **1 decimal, AwayFromZero**, at the last step.
2. **Never aggregate rounded numbers.** Totals, team ratios and weekly sums are computed from raw minutes (3 logs of 20 min = 1.00 h, not 3 x 0.33 = 0.99). Test-enforced.
3. Reports bucket by `WorkDate` (`DateOnly`, already in the employee's office time zone at write time, PLT-07). Instants (blocker raised/resolved, task completion, attendance) are converted to a local date with the **employee's office IANA zone** before bucketing. The server time zone is never used. Date ranges are inclusive `[from, to]`.
4. A **week** starts on `calendar.weekStart` as of that date (CFG-03). A `weekStart` parameter that is not a week-start day is rejected `WEEK_START_MISALIGNED`. Weeks are never split by month; a range that cuts a week yields a **partial period** (`isPartial=true`) containing only in-range days, with no extrapolation.

### 0.2 Per employee, per day building blocks
| Term | Definition |
|---|---|
| Employment window | `[JoinDate, ExitDate or infinity]`. Days outside it have everything = 0 and state `NOT_EMPLOYED`. Deactivated employees stay in historic reports. |
| Scheduled | LVE-05 expected minutes: 0 on week-off or holiday of the employee's office (and outside the window); else `hoursPerDay as of that date x 60`. An approved **working holiday** counts as scheduled = 0 (work there is overtime). |
| Leave | Only `Approved` leave counts. Full day = Scheduled; half day = `round(Scheduled / 2)` (AwayFromZero). Leave on a day with Scheduled = 0 contributes 0. Pending, rejected and cancelled leave are ignored. |
| Expected | `Scheduled - Leave`. This is the "expected hours" shown in weekly summaries. |
| MandatoryEvent | Minutes of non-deleted **activity** logs whose snapshot `Mandatory = true` (CFG-02 rule 5), capped at `Expected`. |
| Available | `max(0, Expected - MandatoryEvent)`. Denominator of default utilization. |
| Logged | Sum of non-deleted logs (task + activity) that day. Soft-deleted logs are **always excluded**. |
| Project | Logs with `Kind = Task`, whatever the task status. Logs on `CANCELLED` tasks are **included** (the time was spent) but the task itself is excluded from completion and estimate math. Task-category MEETING logs stay Project (client calls are project work). |
| Learning / CompanyActivity / Meeting / Other | Activity logs by the snapshot `ReportingBucket` (CFG-02). |
| Unlogged | `max(0, Expected - Logged)`. |
| Overtime | `max(0, Logged - Expected)`. Includes all time logged on week-offs and holidays. |
| **Invariant** | `Leave + Logged + Unlogged = Scheduled + Overtime`. A property test asserts it for every employee-day. |

Multiple projects: each log counts once, to its task's project; a day split over three tasks in two projects sums per project with no double count. Pair programming: both people log the time, so project totals count both (rationale: effort, not elapsed time); documented in the UI footnote. Task reassigned midway: logs stay with the logger; the task's actual effort is the sum over all loggers.

### 0.3 Utilization
`Utilization % = Numerator / Denominator x 100`, where the **numerator and denominator minutes come from a swappable strategy**:

```csharp
public interface IUtilizationStrategy {
    string Key { get; }                                   // from UtilizationStrategyKeys constants
    UtilizationParts Compute(EmployeePeriodTotals t);     // returns (NumeratorMinutes, DenominatorMinutes)
}
```
Returning the parts, not the percentage, is what makes team and period aggregation correct for every strategy (sum parts, then divide).

| Key | Numerator | Denominator |
|---|---|---|
| `ProjectOverAvailable` (default) | Project | Available |
| `ProjectPlusLearningOverAvailable` | Project + Learning | Available |
| `ProjectOverExpected` | Project | Expected (ignores mandatory-event deduction) |

- Denominator = 0 (all leave, holiday-only range, joined after range, fully mandatory-event week) -> `utilizationPct = null`, `utilizationStatus = "NOT_APPLICABLE"`. Never an error, never 0, never infinity. CSV: empty cell. Averages and team ratios use summed parts, so such employees simply contribute nothing.
- Over 100 is valid (overtime) and is **not capped**; the UI shows an "over-aloffice" badge above 110.
- The key actually used is echoed in every response and export (`strategyKey`) so a report is reproducible after the setting changes. Strategies register via keyed DI; unknown key: `UTILIZATION_STRATEGY_UNKNOWN`.

### 0.4 Other metrics
| Metric | Definition |
|---|---|
| Tasks completed (period) | Tasks whose **latest** transition into `COMPLETED` falls in the period (local date) and whose current status is still `COMPLETED`. Completed, reopened, completed again counts once, in the latest period. |
| Completion % (count) | `completed / (all tasks - cancelled)`; null if denominator 0. |
| Completion % (effort) | `sum(estimate of completed) / sum(estimate of non-cancelled)` over tasks with an estimate; null if 0. |
| Estimate vs actual | Per task: estimate (hours x 60) vs **all-time** logged minutes, for tasks that have a log in the range or completed in it. `variancePct = (actual - estimate) / estimate x 100`, null when estimate missing or 0. `overrun = actual > 120% of estimate`. Cancelled tasks are listed with a badge and excluded from totals. |
| Blockers raised / resolved | By local date of `RaisedUtc` / `ResolvedUtc`. `openAtEnd` = raised on or before period end and not resolved by then. |
| Blocker age | `AgeDays` (calendar) and `AgeWorkingDays` (owner's office calendar). "Aged" = `AgeWorkingDays > blocker.escalationWorkingDays`. |
| Resolution time | `ResolvedUtc - RaisedUtc` in hours, for blockers resolved in range: mean and median. |
| Event attendance | Statuses: `Registered`, `Attended` (Present), `Partial` (actual minutes), `Absent` ("registered, absent"), `OptedOut`. Hours use attended/partial minutes only. |
| Attendance rate | `(Attended + Partial) / Registered x 100`; null if 0 registered. Mandatory events also report `compliance = attended / eligible`. |

### 0.5 Data scope (never post-filtered)
Permission to scope, widest held wins: `reports.view.all` -> all; `reports.view.team` -> team; `reports.view.self` -> self. Implemented as `IReportScope.Apply(IQueryable<Employee>)` producing an `EmployeeId IN (...)` predicate **inside the SQL**, so out-of-scope rows are never read.
- **Team** = everyone below the caller in the reporting tree (direct and indirect) plus members of teams the caller leads, resolved from effective-dated reporting lines. For a **current** manager every row of that person counts, past and present. For a **former** manager only rows dated inside the period the person reported to them count (no earlier, no later). The predicate is `(EmployeeId, WorkDate) IN (assignment windows)` inside the SQL.
- An explicit `employeeId`/`teamId` outside the caller's scope returns `403 SCOPE_FORBIDDEN`. Non-existent and out-of-scope ids are indistinguishable (both 403) for non-`all` callers, so ids cannot be enumerated.
- List endpoints silently restrict to scope; totals are over the scoped set only.

### 0.6 Performance contract
| Item | Rule |
|---|---|
| Query | Set-based SQL (EF projection or Dapper) over pre-aggregated per-employee-per-day CTEs; no per-row N+1. Isolation: `READ COMMITTED SNAPSHOT`. |
| Indexes | `WorkLog(EmployeeId, WorkDate) INCLUDE (Minutes, Kind, TaskId, CategoryId, ActivityTypeId, ReportingBucket, MandatorySnapshot) WHERE IsDeleted = 0`; `Leave(EmployeeId, Status, FromDate, ToDate)`; `Holiday(OfficeId, Date)`; `Blocker(RaisedUtc)`, `Blocker(ResolvedUtc)`, `Blocker(TaskId)`; `Task(ProjectId, Status)`; `TaskStatusHistory(TaskId, ToStatus, ChangedUtc)`; `EventParticipation(EventId, EmployeeId)`; `Employee(ManagerId)`, `Employee(TeamId)`. |
| Max range | Weekly: 1 week. Project, utilization, blocker, review pack, event reports: **366 days** (`RANGE_TOO_LARGE`, 422). |
| Paging | Row lists default 25, max 100 (`PAGE_SIZE_TOO_LARGE`); utilization `groupBy=employee` max 500 employees per range. |
| Latency budget | p95 under 2 s for 100 employees x 31 days; under 5 s for 500 employees x 366 days (nightly perf test). |
| Large ranges | Screens always page. Exports above 50,000 rows run **async** (RPT-07). |
| Caching | Results are not cached (freshness over speed); only reference data (settings, calendar) is. |

### 0.7 Shared screen shell (wireframed once, referenced by every report)
```text
+------------------------------------------------------------------------------------+
| [PageHeader] <Report title>                       [ExportButton v CSV | PDF(P2)]     |
+------------------------------------------------------------------------------------+
| [FilterBar] [DateRangePicker 2026-12-01 - 2026-12-31]  Team [ All v ]  <report filters>
|              ( Apply )  ( Reset )            Strategy: ProjectOverAvailable (i)    |
+------------------------------------------------------------------------------------+
| [StatCard] x N  (headline numbers)                                                 |
| chart area ([BarChart] / [DonutChart])                                             |
| [DataTable] sortable, paginated   < 1 2 3 >   25 per page v                        |
+------------------------------------------------------------------------------------+
| ! Partial data banner (when some rows/members are outside scope or period partial) |
```

### 0.8 Common UI states (apply to every report unless overridden)
| State | Behaviour |
|---|---|
| Loading | Skeleton for [StatCard], chart and [DataTable]; filters stay interactive; previous request cancelled on change |
| Empty | [EmptyState] "No data for these filters" + Reset; zero-value rows still render if the period has scheduled time |
| Error | [ErrorBanner] with traceId and Retry; filters retained |
| Forbidden | 403 page via [PermissionGate]; hub hides reports the user cannot open |
| Partial | Banner "Some members are outside your scope" or "Period is partial (n of 7 days)" |

Common error codes: `VALIDATION_FAILED`, `RANGE_TOO_LARGE`, `FROM_AFTER_TO`, `SCOPE_FORBIDDEN`, `UNAUTHENTICATED`, `FORBIDDEN`, `PAGE_SIZE_TOO_LARGE`.

---

## RPT-01 Weekly summary

### 1. Purpose
One week for one developer: hours by category, tasks completed, blockers, events, leave, expected versus logged, and a plain-language digest. Doubles as the data source for the weekly timesheet pre-fill (TMS-01).

### 2. Actors and permissions
`reports.view.self` (DEV, MGR, ADM: own), `reports.view.team` (MGR: direct reports and led teams), `reports.view.all` (REV, ADM: anyone). Scope per 0.5. Export additionally needs `reports.export`.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Weekly summary          [ExportButton v]                              |
| Employee [ Asha Rao v ] (hidden for self-only)  Week [ < 2026-12-07 - 2026-12-13 > ]|
+------------------------------------------------------------------------------------+
| [StatCard] Logged   [StatCard] Expected  [StatCard] Utilization  [StatCard] Overtime|
|   37.50 h              32.00 h               78.1 %                 0.00 h          |
+------------------------------------------------------------------------------------+
| Day grid  (state chips)                                                            |
| Mon 07  | Tue 08  | Wed 09  | Thu 10   | Fri 11  | Sat 12  | Sun 13                |
| 8.00 h  | 7.50 h  | LEAVE   | HALF 4h  | HOLIDAY | WEEK-OFF| WEEK-OFF              |
| ok      | SHORT   | 8.00 h  | 4.00 h   |         |         |                       |
+------------------------------------------------------------------------------------+
| Hours by category [BarChart]            | Time split [DonutChart]                  |
| Development   ############ 18.0         |  Project 78%  Learning 10%               |
| Bug fixing    #####  6.5                |  Company 8%   Meeting 4%                 |
| Learning      ###  4.0                  |                                          |
+------------------------------------------------------------------------------------+
| Tasks completed (3)  [DataTable] Task | Project | Est | Actual                     |
| Blockers: raised 2, resolved 1, open at week end 1                                 |
| Events: Learn and Code (Attended 2.0 h), Sports day (Registered, absent)           |
| Leave: Wed full day (Casual), Thu half day (Sick)                                  |
| Digest: "Asha logged 37.5 of 32 expected hours. 3 tasks completed. 1 blocker open."|
+------------------------------------------------------------------------------------+
```
Shared screen shell (0.7) for the filter bar and states.

### 4. Flow
```mermaid
flowchart TD
  A[Open /reports/weekly] --> B[Resolve scope from permissions]
  B --> C{employeeId given and in scope?}
  C -- no --> X[403 SCOPE_FORBIDDEN]
  C -- yes --> D{weekStart aligned to week start day?}
  D -- no --> Y[422 WEEK_START_MISALIGNED]
  D -- yes --> E[Load calendar, leave, logs, tasks, blockers, events in set-based queries]
  E --> F[Compute day states and metrics 0.2 to 0.4]
  F --> G[Compose digest from message keys]
  G --> H{Any section failed?}
  H -- yes --> I[200 with section status ERROR for that block]
  H -- no --> J[200 full summary]
```

### 5. Business rules and validations
1. `weekStart` is required, a date aligned to the configured week start; `employeeId` defaults to the caller. Future weeks are allowed (shows scheduled and leave, no logs).
2. Day `state`: `NOT_EMPLOYED`, `HOLIDAY`, `WEEKOFF`, `LEAVE` (full), `HALF_LEAVE`, `MISSING` (Expected > 0 and Logged = 0), `SHORT` (0 < Logged < Expected), `OK`, `OVERTIME`. Today and future days are never `MISSING`; today is `PENDING`.
3. Header numbers: `scheduled`, `leave`, `expected`, `logged`, `overtime`, `utilizationPct` (0.3, strategy), by-category minutes (task logs by task category, activity logs by the activity's default category; none -> "Uncategorised"), by-bucket minutes, by-project minutes.
4. A week where the employee joined on Wednesday shows Mon-Tue `NOT_EMPLOYED`, scheduled from Wednesday only. A week with an exit date mirrors this. Partial flags `joinedInPeriod` / `leftInPeriod`.
5. Cross-month weeks (Dec 28 - Jan 3) are a single week; nothing splits at the month boundary.
6. Tasks completed per 0.4. Blockers: raised/resolved/openAtEnd lists with ids. Events: each event the employee was registered for in the week with status and attended minutes. Leave: approved only.
7. Digest: composed by `IDigestComposer` from message keys with parameters (`weekly.digest.hours`, `.tasks`, `.blockers`, `.leave`); no free-text AI; localisable (PLT-15). Plain-text output is the same lines joined.
8. Category deactivated after logs were made still appears, labelled inactive (CFG-01).
9. Summary reflects live data. Approved-timesheet weeks are immutable, but corrections via TMS-04 may change numbers; the response carries `timesheetStatus` so the UI can show "Approved on <date>".
10. Performance: one week, one employee; p95 under 300 ms.

### 6. UI states
Per 0.8, plus: Empty = a week with zero scheduled and zero logged shows "Nothing scheduled (holiday week)", not an error. Partial: a failed section (for example events) renders an inline "could not load" card while the rest shows.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/weekly | `reports.view.self` or `.team` or `.all` | `weekStart`, `employeeId?` | summary: header minutes, `days[]`, `byCategory[]`, `byBucket[]`, `byProject[]`, `tasksCompleted[]`, `blockers{}`, `events[]`, `leave[]`, `digest{lines[{key,params}],text}`, `strategyKey`, `timesheetStatus` | WEEK_START_MISALIGNED, SCOPE_FORBIDDEN, VALIDATION_FAILED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S01 | Given an 8-hour scheduled day with 3 logs of 20 min, 60 min, 400 min, when summarised, then logged = 480 min and 8.00 h (no rounding drift) | Unit |
| RPT-S02 | Given 3 logs of 20 min, then hours show 1.00 not 0.99 | Unit |
| RPT-S03 | Given a full-day approved leave on Wednesday, then expected for the week drops by 8 h and Wed state = LEAVE | Unit |
| RPT-S04 | Given a half-day leave and hoursPerDay 7.25, then the leave is 218 min (217.5 rounds away from zero) | Unit |
| RPT-S05 | Given a holiday on Friday, then Fri is HOLIDAY, scheduled 0, not MISSING | Unit |
| RPT-S06 | Given work logged on Saturday (week-off), then overtime includes it and the invariant Leave+Logged+Unlogged = Scheduled+Overtime holds | Unit |
| RPT-S07 | Given a week of Dec 28 - Jan 3, then one summary covers all 7 days across the year boundary | Unit |
| RPT-S08 | Given an employee who joined Wednesday, then Mon-Tue are NOT_EMPLOYED and scheduled starts Wednesday | Unit |
| RPT-S09 | Given soft-deleted logs, then they are excluded from every total | Integration |
| RPT-S10 | Given a task completed, reopened and completed again in different weeks, then it counts in the latest week only | Integration |
| RPT-S11 | Given a developer requests another developer's id, then 403 SCOPE_FORBIDDEN | Integration |
| RPT-S12 | Given a manager requests a developer from a different team, then 403 SCOPE_FORBIDDEN and the body does not reveal whether the id exists | Integration |
| RPT-S13 | Given weekStart that is a Tuesday and weekStart setting Monday, then 422 WEEK_START_MISALIGNED | Unit |
| RPT-S14 | Given a log timestamped 23:30 UTC for a Tokyo employee, then it is bucketed on the Tokyo local WorkDate | Unit |
| RPT-S15 | Given the DST change week in London, then expected hours remain 5 x hoursPerDay | Unit |
| RPT-S16 | Given a registered but unattended event, then it shows "Registered, absent" with 0 minutes | Integration |
| RPT-S17 | Given the events section fails, then the response is 200 with that section ERROR and other sections intact | Integration |
| RPT-S18 | Given a reviewer (reports.view.all), then any employee's week returns 200 | Integration |
| RPT-S19 | Given the page renders a summary, then the day grid chips match the API `state` values and the digest text is shown | Component |
| RPT-S20 | Given a self-only user, then the employee selector is not rendered | Component |

---

## RPT-02 Project-wise report

### 1. Purpose
For one project (or all visible projects): effort by member and category, completion, estimate versus actual, blockers. Answers "where did the project's time go" (scenario 72).

### 2. Actors and permissions
`reports.view.team` (MGR) or `reports.view.all` (ADM, REV). Developers have no access.
- MGR: projects they own or are a member of. As **owner**: all members' effort. As non-owner member: effort rows only for people in their hierarchy scope (the person themselves plus everyone under them, within the date windows above); project totals are flagged `partial=true`.
- ADM/REV: all projects.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Project report: Billing Revamp   (Internal)  [Active]  [ExportButton v]|
| [FilterBar] [DateRangePicker]  Project [ Billing Revamp v ]  Members [ All v ]     |
+------------------------------------------------------------------------------------+
| [StatCard] Effort    [StatCard] Completion    [StatCard] Estimate vs actual         |
|  412.5 h              62.5% by count           Est 380 h / Act 412.5 h  +8.6%       |
|                       58.0% by effort                                              |
+------------------------------------------------------------------------------------+
| Effort by member [BarChart]               | Effort by category [DonutChart]        |
|  Asha   ########## 160.0 h (38.8%)        |  Dev 61%  Test 18%  Bug 14%  Other 7%  |
|  Ravi   ######## 128.5 h                  |                                        |
+------------------------------------------------------------------------------------+
| Weekly effort trend [BarChart]  W49 W50 W51 W52 ...                                |
+------------------------------------------------------------------------------------+
| Tasks [DataTable]  Title | Status | Assignee | Est | Actual | Var % | Flags         |
|  Fix rounding   | Completed | Asha | 6.0 | 7.5  | +25.0 | [OVERRUN]                  |
|  Spike export   | Cancelled | Ravi | 4.0 | 1.0  |  -    | [CANCELLED]                |
| Blockers: open 2 | resolved in range 5 | avg resolution 18.2 h                     |
| ! Partial: 3 members outside your team are hidden. Project totals are partial.     |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[Select project and range] --> B{range > 366 days or from > to?}
  B -- yes --> X[422 RANGE_TOO_LARGE or FROM_AFTER_TO]
  B -- no --> C{caller can see project?}
  C -- no --> Y[403 SCOPE_FORBIDDEN]
  C -- yes --> D{caller owns project or has all scope?}
  D -- no --> E[Restrict effort rows to team scope, partial=true]
  D -- yes --> F[All members]
  E --> G[Aggregate effort, tasks, blockers in SQL]
  F --> G
  G --> H[Compute completion and estimate vs actual per 0.4]
  H --> I[200]
```

### 5. Business rules and validations
1. `from`/`to` required, `from <= to`, max 366 days. Default range = project start to today (capped at 366 days, then `RANGE_TOO_LARGE` asks the user to choose).
2. Effort in range = non-deleted task logs of the project's tasks by `WorkDate`, including logs by deactivated users and logs on cancelled tasks.
3. Effort by member shows `minutes`, `pctOfProject`; percentages are of the visible total and sum to 100.0 only up to rounding (UI footnote); never normalised.
4. Completion and estimate vs actual per 0.4. Tasks with no estimate are counted in completion-by-count but excluded from effort-weighted completion and variance, and flagged `NO_ESTIMATE`.
5. Task moved between projects (scenario 81): time follows the task; effort in range is attributed to the task's **current** project for all dates. Documented trade-off; the move is audited.
6. Project renamed/archived/merged: report uses the stable `ProjectId` and shows the current name plus `formerNames[]` if renamed within range. Archived projects remain reportable.
7. Task status counts include all five statuses; `BLOCKED` counts as open.
8. Billable vs internal shown from `Project.Type`; `billableMinutes` = project minutes if type is Billable, else 0.
9. Weekly trend buckets by the week-start rule; the first and last bars may be partial.
10. A project with no logs in range returns zeros and its tasks, not 404.

### 6. UI states
Per 0.8. Partial is first-class here (non-owner manager). Empty: "No effort logged in this period" with the task list still shown.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/projects | `reports.view.team` or `.all` | `from`, `to`, `status?`, `type?`, paging | per-project rows: effort, completion %, est vs actual, open blockers | RANGE_TOO_LARGE, FROM_AFTER_TO |
| GET | /api/v1/reports/projects/{projectId} | `reports.view.team` or `.all` | `from`, `to`, `memberId?` | header, `effortByMember[]`, `effortByCategory[]`, `weeklyTrend[]`, `completion{}`, `estimateVsActual{totals,tasks[]}`, `blockers{}`, `partial` | RESOURCE_NOT_FOUND (all-scope only), SCOPE_FORBIDDEN, RANGE_TOO_LARGE |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S21 | Given a project with logs from 3 members, then effort by member sums to the project total from raw minutes | Integration |
| RPT-S22 | Given 4 of 8 tasks completed (1 cancelled), then completion by count = 4/7 = 57.1% | Unit |
| RPT-S23 | Given completed tasks estimated 10 h of 20 h total non-cancelled estimate, then effort completion = 50.0% | Unit |
| RPT-S24 | Given no task has an estimate, then effort completion and variance are null, not 0 or an error | Unit |
| RPT-S25 | Given actual 7.5 h vs estimate 6 h, then variance = +25.0% and OVERRUN is flagged (above 120%) | Unit |
| RPT-S26 | Given actual exactly 120% of estimate, then OVERRUN is not flagged (strictly above) | Unit |
| RPT-S27 | Given a cancelled task with 1 h logged, then its minutes count in effort but it is excluded from completion and variance totals | Unit |
| RPT-S28 | Given a task moved from project A to B, then its all-time logs appear under B in the report | Integration |
| RPT-S29 | Given a manager who is a non-owner member, then only team-scope members appear and `partial=true` | Integration |
| RPT-S30 | Given a manager with no relation to the project, then 403 SCOPE_FORBIDDEN | Integration |
| RPT-S31 | Given range of 400 days, then 422 RANGE_TOO_LARGE; from after to gives FROM_AFTER_TO | Unit |
| RPT-S32 | Given a project renamed within the range, then the report shows the current name and formerNames | Integration |
| RPT-S33 | Given a user who left the company logged time, then the member still appears with their historic minutes | Integration |
| RPT-S34 | Given a developer role user (no team/all permission), then 403 FORBIDDEN | Integration |
| RPT-S35 | Given a non-owner view, then the partial banner renders and totals are labelled partial | Component |

---

## RPT-03 Utilization report

### 1. Purpose
Shows how available time was used: project versus learning versus company activities versus meetings versus leave, per employee, team or week, with a fair, comparable utilization percentage (scenarios 70, 71, 74).

### 2. Actors and permissions
`reports.view.team` (MGR: team), `reports.view.all` (ADM, REV: org). Developers see their own numbers inside RPT-01 only. Scope per 0.5.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Utilization                                       [ExportButton v]    |
| [FilterBar] [DateRangePicker 2026-12-01 - 2026-12-31] Team [ Platform v ]          |
|   Group by ( ) Employee (o) Team ( ) Week   Strategy [ ProjectOverAvailable v ]    |
+------------------------------------------------------------------------------------+
| [StatCard] Utilization 74.2%  [StatCard] Available 3,120 h  [StatCard] Overtime 41 h|
+------------------------------------------------------------------------------------+
| Where did time go [DonutChart]       | Utilization by employee [BarChart]          |
|  Project 68%  Learning 9%            | Asha  ############ 83.4 %                   |
|  Company 6%  Meeting 5%              | Ravi  ##########   71.0 %                   |
|  Leave 8%  Unlogged 4%               | Mei   -- N/A (on leave all month)           |
+------------------------------------------------------------------------------------+
| [DataTable] sortable                                                               |
| Employee | Sched | Leave | Mand.Ev | Avail | Project | Learn | Company | Meet | Over| Util%
| Asha Rao | 168.0 | 16.0  |  8.0    | 144.0 | 120.1   | 10.0  |  8.0    | 6.0  | 0.0 | 83.4
| Ravi N.  | 168.0 |  0.0  |  0.0    | 168.0 | 119.3   |  4.0  |  2.0    | 9.0  | 6.0 | 71.0
| Mei Lin  | 168.0 |168.0  |  0.0    |   0.0 |   0.0   |  0.0  |  0.0    | 0.0  | 0.0 | N/A
| Totals   | 504.0 | 184.0 |  8.0    | 312.0 | 239.4   | 14.0  | 10.0    | 15.0 | 6.0 | 76.7
|                                                  < 1 2 >  50 per page v            |
| ! Joined mid-period: 1 employee (shown with [NEW] badge)   Strategy used: shown above|
+------------------------------------------------------------------------------------+
```
Shell per 0.7. (Column labels abbreviated for width; real table scrolls horizontally.)

### 4. Flow
```mermaid
flowchart TD
  A[Choose range, group, strategy] --> B[Validate range and strategy key]
  B -- invalid --> X[422]
  B -- ok --> C[Resolve scope to employee id set in SQL]
  C --> D[Per employee-day: scheduled, leave, mandatory event, logged by bucket]
  D --> E[Roll up to group: sum raw minutes]
  E --> F[IUtilizationStrategy returns numerator and denominator]
  F --> G{denominator = 0?}
  G -- yes --> H[pct null, NOT_APPLICABLE]
  G -- no --> I[pct = num / den x 100, round 1dp]
  H --> J[Add totals row from summed parts]
  I --> J
  J --> K[200 + strategyKey]
```

### 5. Business rules and validations
1. All definitions from 0.2 and 0.3. Default formula: `project / (expected - approved leave - mandatory event) x 100` where "expected" is scheduled minutes, i.e. `Project / Available`.
2. `from`/`to` required, max 366 days, `from <= to`. `groupBy`: `employee | team | week`. `strategy` optional, defaults to `reports.utilization.strategy`.
3. **Fair comparison:** two employees with different leave and mandatory-event loads are compared on `Available`, never on raw hours; both denominators are shown in the table.
4. **Mid-period joiners/leavers:** days outside the employment window add nothing to any column; the row carries `joinedInPeriod`/`leftInPeriod` flags. A joiner's first-month report includes onboarding activity hours in the Learning/Company buckets (scenario 76).
5. **Long leave / sabbatical** (scenario 42): such employees have Available = 0 and appear with N/A; they never drag team averages down because team % is the ratio of summed parts.
6. **Team ratio = sum(numerators) / sum(denominators)**, not the mean of percentages. Week grouping computes each week separately (partial first/last weeks use only in-range days).
7. **Holiday + half-day + offsite period** (scenario 74): holiday days scheduled 0; a half-day leave cuts Expected by half; an offsite that is a mandatory activity is deducted from Available (capped at Expected).
8. Mandatory-event minutes capped at Expected so Available never goes negative; extra is Overtime only if Logged exceeds Expected.
9. Rounding per 0.1: hours 2 dp, pct 1 dp, AwayFromZero. `12.25 -> 12.3`, `0.125 h -> 0.13 h`.
10. Totals row is computed from raw sums, never from the displayed rows.
11. Reconciliation: for every row, `Leave + Logged + Unlogged = Scheduled + Overtime`; response carries `reconciles: true` and a failing row fails the request with 500 `REPORT_INVARIANT_VIOLATED` plus a critical log (a data bug must not produce a plausible wrong report).
12. Pagination for `groupBy=employee`: default 50, max 100 per page, max 500 employees per range; totals cover the whole scoped set, not just the page.
13. Performance per 0.6; ranges above 92 days with `groupBy=employee` and 500 employees are recommended to export async.

### 6. UI states
Per 0.8. Empty: "No employees in scope for this team". N/A cells show "N/A" with tooltip "No available hours in this period". Partial: banner for partial week/period and joiners.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/utilization | `reports.view.team` or `.all` | `from`, `to`, `groupBy`, `teamId?`, `employeeId?`, `strategy?`, `page`, `pageSize` | `{strategyKey, rows[{key,label,scheduled,leave,mandatoryEvent,available,project,learning,companyActivity,meeting,other,unlogged,overtime,utilizationPct,utilizationStatus,flags}], totals, page}` | RANGE_TOO_LARGE, FROM_AFTER_TO, UTILIZATION_STRATEGY_UNKNOWN, SCOPE_FORBIDDEN, REPORT_INVARIANT_VIOLATED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S36 | Given scheduled 160 h, leave 16 h, mandatory events 8 h, project 120 h, then utilization = 120/136 = 88.2% | Unit |
| RPT-S37 | Given available = 0 (all leave), then pct is null with NOT_APPLICABLE, no exception | Unit |
| RPT-S38 | Given project 1 h and available 8 h, then 12.5%; given 2/3 then 66.7% (1 dp AwayFromZero) | Unit |
| RPT-S39 | Given 0.125 h aggregate, then hours show 0.13 (not banker's 0.12) | Unit |
| RPT-S40 | Given employee A 100% on 10 h available and B 0% on 90 h available, then team = 10.0% (ratio of sums), not 50.0% | Unit |
| RPT-S41 | Given an employee on leave all month in the team, then team % equals the others' ratio (they add 0/0) | Unit |
| RPT-S42 | Given mandatory event of 10 h on an 8 h day, then mandatory deduction is capped at Expected and Available = 0 | Unit |
| RPT-S43 | Given a 24 h day logged on a week-off, then Overtime = 1440 min and Available stays 0 | Unit |
| RPT-S44 | Given a half-day leave plus a 2 h mandatory town hall, then Available = 8 - 4 - 2 = 2 h | Unit |
| RPT-S45 | Given an employee who joined on the 15th, then days before the 15th contribute 0 to every column and joinedInPeriod=true | Unit |
| RPT-S46 | Given an employee who left on the 10th, then days after contribute 0 and leftInPeriod=true; their logs before remain | Unit |
| RPT-S47 | Given a range Dec 28 - Jan 3 with groupBy=week, then one week row spans the year boundary | Unit |
| RPT-S48 | Given a range starting mid-week, then the first week row is partial and uses only in-range days | Unit |
| RPT-S49 | Given strategy ProjectPlusLearningOverAvailable, then numerator includes learning bucket minutes and the response echoes that key | Unit |
| RPT-S50 | Given the setting changes after a report is exported, then the export still states the original strategyKey | Integration |
| RPT-S51 | Given any employee-day, then Leave + Logged + Unlogged = Scheduled + Overtime (property test, 10,000 random days) | Unit |
| RPT-S52 | Given a manager of team A, when requesting teamId of team B, then 403 SCOPE_FORBIDDEN; when omitting teamId, only team A employees are returned | Integration |
| RPT-S53 | Given a manager, then the SQL contains the scope predicate and no out-of-scope employee row is read (query-log assertion) | Integration |
| RPT-S54 | Given a reviewer, then all employees are returned, paged 50 at a time, totals cover all pages | Integration |
| RPT-S55 | Given 367 days, then 422 RANGE_TOO_LARGE | Unit |
| RPT-S56 | Given logs on cancelled-task and soft-deleted logs, then cancelled-task minutes count as Project and deleted ones do not | Integration |
| RPT-S57 | Given N/A and over-110% rows, then the table shows "N/A" and the over-aloffice badge | Component |

---

## RPT-04 Blocker report

### 1. Purpose
Open and aged blockers, how fast they get resolved, and which blocker types keep recurring (scenarios 62, 65).

### 2. Actors and permissions
`reports.view.team` (blockers whose task assignee or raiser is in the manager's team) or `reports.view.all`. Priority P2.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Blocker report                                   [ExportButton v]     |
| [FilterBar] [DateRangePicker]  Project [All v] Team [All v] Type [All v] Severity [All v]
+------------------------------------------------------------------------------------+
| [StatCard] Open now 12  [StatCard] Aged 4  [StatCard] Avg resolution 21.4 h  Median 9.0 h
+------------------------------------------------------------------------------------+
| Top blocker types [BarChart]            | By severity [DonutChart]                 |
|  ACCESS          ########## 14  [RECUR] |  Critical 8%  High 31%  Med 44%  Low 17% |
|  ENVIRONMENT     #######    10  [RECUR] |                                          |
|  REVIEW_PENDING  ####        6          |                                          |
+------------------------------------------------------------------------------------+
| Open blockers [DataTable]                                                          |
| Task | Type | Severity | Owner | Raised | Age (days / working) | Escalated | Tasks   |
| API-42 | ACCESS | High | IT Admin | 2026-12-02 | 8 / 6 | [Escalated] | 1             |
| ENV-9  | ENVIRONMENT | Med | DevOps | 2026-12-09 | 1 / 1 | -          | 5             |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[Apply filters] --> B[Validate range and scope]
  B -- invalid --> X[422 / 403]
  B -- ok --> C[Query open-at-end, raised-in-range, resolved-in-range]
  C --> D[Compute age in calendar and working days per owner office]
  D --> E[Group by type, severity, owner]
  E --> F[Flag recurring types]
  F --> G[200]
```

### 5. Business rules and validations
1. Range required, max 366 days. Sets: *open at end*, *raised in range*, *resolved in range* (0.4).
2. Aged = `AgeWorkingDays > blocker.escalationWorkingDays`. Working days use the **owner's office** calendar (holidays excluded). Escalated flag from BLK-03.
3. Resolution time mean and median over blockers resolved in range; with zero resolved both are null. Median of an even count = average of the two middle values.
4. **Recurring type:** a type with count >= 3 in range (threshold constant `ReportThresholds.RecurringBlockerCount`). Top 5 types sorted by count then most recent.
5. A blocker linked to many tasks (BLK-05) counts **once** in blocker counts and shows `taskCount`; per-task views multiply naturally.
6. Blockers on deleted/cancelled tasks still count (history). Scope: team scope uses the raiser's or the task assignee's team membership; a shared blocker is visible if **any** linked task is in scope, and the row shows only in-scope tasks.
7. Filters combine with AND; `type` and `severity` use the enums as constants (no strings in code).
8. Idle time logged to the category tagged with purpose `BLOCKED_WAITING` (scenario 64) is shown as an hours stat "Time lost to blockers" (sum of that category's minutes in scope); when no category has that purpose the stat shows "Not configured" (CFG-01 addendum).

### 6. UI states
Per 0.8. Empty: "No blockers in this period" shown with a positive tone. Partial: shared blocker with out-of-scope tasks shows "+2 tasks outside your scope".

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/blockers | `reports.view.team` or `.all` | `from`, `to`, `projectId?`, `teamId?`, `type?`, `severity?`, `status?`, paging | `{stats, byType[], bySeverity[], rows[], timeLostMinutes}` | RANGE_TOO_LARGE, SCOPE_FORBIDDEN, VALIDATION_FAILED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S58 | Given a blocker raised Friday and now Tuesday with a Monday holiday and escalation = 2, then AgeWorkingDays = 1 and it is not aged | Unit |
| RPT-S59 | Given 3 resolution times 2 h, 4 h, 12 h, then mean 6.0 h and median 4.0 h | Unit |
| RPT-S60 | Given 4 resolved times, then median is the mean of the two middle values | Unit |
| RPT-S61 | Given no blocker resolved in range, then mean and median are null | Unit |
| RPT-S62 | Given type ACCESS appears 3 times, then it is flagged recurring; 2 times is not | Unit |
| RPT-S63 | Given one blocker linked to 5 tasks, then it counts as 1 blocker with taskCount 5 | Integration |
| RPT-S64 | Given a manager, when a shared blocker links one team task and one foreign task, then the row appears with only the team task listed | Integration |
| RPT-S65 | Given a blocker open across the range end but resolved after, then it is open at end | Unit |
| RPT-S66 | Given a manager requests another team's id, then 403 SCOPE_FORBIDDEN | Integration |
| RPT-S67 | Given logs on the category tagged BLOCKED_WAITING, then "time lost" equals their minutes in scope | Integration |
| RPT-S68 | Given the table, when sorted by age, then oldest first and aged rows show the escalated badge | Component |

---

## RPT-05 Review pack for one employee

### 1. Purpose
A read-only period summary used in performance reviews: delivery, projects, learning, events, blockers handled, utilization, leave and timesheet history, with enough context to compare fairly (scenarios 69, 70, 76).

### 2. Actors and permissions
`reports.view.team` (MGR: own team members, **not themselves**) or `reports.view.all` (REV, ADM). The pack is not available for self-service (`SCOPE_FORBIDDEN`). Priority P2. Every view is audited (ADT-02 business event `ReviewPackViewed`) because it is sensitive.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Review pack: Asha Rao  (Senior Dev, Platform)        [ExportButton v] |
| [FilterBar] [DateRangePicker 2026-07-01 - 2026-09-30]  Quick: Month | Quarter | Year |
+------------------------------------------------------------------------------------+
| [StatCard] Utilization 84.2% | Tasks delivered 31 | Learning 36.0 h | Events 9      |
| Available 460 h  Leave 40 h  Overtime 22 h  Estimate accuracy 1.08 (actual/estimate)|
+------------------------------------------------------------------------------------+
| Time split [DonutChart]            | Weekly utilization [BarChart] W27 ... W39     |
+------------------------------------------------------------------------------------+
| Projects [DataTable] Project | Hours | Tasks done | Share                           |
| Delivered tasks [DataTable] Task | Project | Completed | Est | Actual | Var %         |
| Learning and events: sessions presented 2, attended 7, courses 1 (36.0 h)          |
| Blockers handled: raised 6, resolved 9 (as owner), avg resolution 14.0 h           |
| Timesheets: Approved 11 | Returned 1 | Unlocked 0 | Missing 1                       |
| Context: joined 2026-08-18 (partial period), leave 5 days, 1 offsite (mandatory)   |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
sequenceDiagram
  participant U as Reviewer or Manager
  participant API
  participant S as ReportScope
  participant R as ReviewPackBuilder
  participant A as Audit
  U->>API: GET review-pack/{employeeId}?from&to
  API->>S: employee in scope? (self excluded)
  alt not in scope
    API-->>U: 403 SCOPE_FORBIDDEN
  else in scope
    API->>R: build sections (weekly utilization, delivery, learning, events, blockers, timesheets)
    R-->>API: pack
    API->>A: write ReviewPackViewed(actor, employee, range)
    API-->>U: 200 pack
  end
```

### 5. Business rules and validations
1. Range max 366 days; presets are convenience only (month, quarter = calendar quarter, year).
2. Sections: headline metrics (0.3, 0.4), time split, weekly utilization series, projects (hours, tasks delivered, share), delivered tasks with estimate vs actual, learning hours (Learning bucket + activities of `SELF_LEARNING`, `LEARN_AND_CODE`, `TRAINING` types; **presenting** a session counts under `KNOWLEDGE_SHARING` and is listed separately), events (attended, organised, partial, registered-absent), blockers handled (raised by, **owned and resolved by** the employee), leave days taken by type, timesheet outcomes per week.
3. Estimate accuracy = `sum(actual) / sum(estimate)` over delivered tasks having an estimate; null if none; shown 2 dp.
4. Fairness context block always printed: joined/left dates, leave days, mandatory event hours, partial-period flags. A review with `joinedInPeriod=true` shows "partial period" prominently.
5. Reviewer is read-only; the page contains no write action. Managers cannot open their own pack (even if they appear in their own team set).
6. Employee exited: pack still available; data retention rules in PLT-18 apply.
7. p95 under 3 s for a 366-day pack; sections computed concurrently from the same snapshot-isolated connection.

### 6. UI states
Per 0.8. Partial: a failed section renders its own error card; headline metrics still shown. Forbidden when a manager opens an employee outside the team.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/review-pack/{employeeId} | `reports.view.team` or `.all` | `from`, `to` | sections object as above + `context{}` + `strategyKey` | SCOPE_FORBIDDEN, RANGE_TOO_LARGE, FROM_AFTER_TO |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S69 | Given a quarter with 31 delivered tasks, then tasksDelivered=31 counting each task once at its latest completion | Integration |
| RPT-S70 | Given delivered tasks with estimates 10 h and actual 10.8 h, then accuracy = 1.08 | Unit |
| RPT-S71 | Given no delivered task has an estimate, then accuracy is null | Unit |
| RPT-S72 | Given two employees, A with 40 h leave and B with none, then each pack's utilization uses their own Available and the context block shows leave | Unit |
| RPT-S73 | Given an employee who joined mid-quarter, then the pack is flagged partial and weekly series starts at the join week | Unit |
| RPT-S74 | Given a manager opens their own id, then 403 SCOPE_FORBIDDEN | Integration |
| RPT-S75 | Given a reviewer opens a pack, then an audit entry ReviewPackViewed exists with actor, employee, range | Integration |
| RPT-S76 | Given a presented Learn and Code session, then it is listed under knowledge sharing, not learning-attended | Integration |
| RPT-S77 | Given a resolved blocker owned by the employee but raised by another, then it counts under "handled" | Integration |
| RPT-S78 | Given the page opened as reviewer, then no edit or action buttons render | Component |

---

## RPT-06 Event participation report

### 1. Purpose
Who attended company events, who registered but did not, and total hours spent on events (scenario 73).

### 2. Actors and permissions
`reports.view.all` (ADM, REV) only. Priority P2.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Event participation                              [ExportButton v]     |
| [FilterBar] [DateRangePicker]  Type [All v]  Mandatory [Any v]  Team [All v]       |
| [Tabs]  By event | By employee                                                     |
+------------------------------------------------------------------------------------+
| [StatCard] Events 14 | Attendance rate 81.4% | Mandatory compliance 96.0% | Hours 1,102.5
+------------------------------------------------------------------------------------+
| By event [DataTable]                                                               |
| Date | Event | Type | Mand | Eligible | Reg | Attended | Partial | Absent | Hours | Rate
| 12-18| Learn&Code: Clean Arch | LEARN_AND_CODE | N | 120 | 64 | 55 | 3 | 6 | 118.0 | 90.6
| 12-20| Town hall | TOWN_HALL | Y | 120 | 120 | 115 | 0 | 5 | 230.0 | 95.8             |
| Attendance by type [BarChart]                                                      |
+------------------------------------------------------------------------------------+
```
By-employee tab: Employee | Events attended | Partial | Registered-absent | Hours.

### 4. Flow
```mermaid
flowchart TD
  A[Filters] --> B[Validate range, all-scope]
  B -- no permission --> X[403]
  B -- ok --> C[Events in range joined to eligibility and participations]
  C --> D[Count statuses, sum attended minutes]
  D --> E[Compute rates, nulls on zero denominators]
  E --> F[200]
```

### 5. Business rules and validations
1. Range max 366 days; includes cancelled events only when `includeCancelled=true` (shown with badge, zero hours).
2. Per event: `eligible` (employees eligible by team rules and active on event date), `registered` (not opted out), `attended`, `partial`, `absent` (registered, no attendance), `optedOut`, `hours` = attended + partial actual minutes / 60.
3. `attendanceRate = (attended+partial)/registered`; `compliance` (mandatory events) `= (attended+partial)/eligible`. Zero denominator -> null.
4. Mandatory events: auto-created logs mean "registered" = eligible; absent = confirmed no-show.
5. Multi-day events (tournaments) are one event row, hours summed across days; the by-employee tab lists each day's minutes in a drawer.
6. Rescheduled events report on their final date; the cancelled/moved log clean-up (EVT-06) is not double counted.
7. Employees on approved leave on the event day are **not** counted as absent: status `ExcusedLeave`, excluded from the compliance denominator.
8. REV and ADM only; team filter is a filter, not a scope.

### 6. UI states
Per 0.8. Empty: "No events in this period". Partial: none (all-scope), except a failed tab shows its own error.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/reports/event-participation | `reports.view.all` | `from`, `to`, `view=event|employee`, `typeId?`, `mandatory?`, `teamId?`, `includeCancelled?`, paging | `{stats, rows[], byType[]}` | RANGE_TOO_LARGE, FROM_AFTER_TO, VALIDATION_FAILED |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S79 | Given 100 registered, 70 attended, 10 partial, 20 absent, then rate = 80.0% | Unit |
| RPT-S80 | Given an event with zero registrations, then rate is null, not an error | Unit |
| RPT-S81 | Given a mandatory event with 120 eligible and 115 attended, then compliance = 95.8% | Unit |
| RPT-S82 | Given an employee on approved leave on the event day, then status ExcusedLeave and excluded from compliance denominator | Unit |
| RPT-S83 | Given a partial attendance of 60 of 120 min, then hours = 1.00 and status Partial | Unit |
| RPT-S84 | Given a 3-day tournament, then one event row with summed hours and per-day detail by employee | Integration |
| RPT-S85 | Given a cancelled event and includeCancelled=false, then it is absent; true shows it with 0 hours | Integration |
| RPT-S86 | Given a manager or developer calls the endpoint, then 403 FORBIDDEN | Integration |
| RPT-S87 | Given the by-employee tab, then registered-absent employees appear with 0 hours | Integration |

---

## RPT-07 Export (CSV P1, PDF P2)

### 1. Purpose
Export any report exactly as it appears on screen, synchronously for small outputs and asynchronously for large ones, safely and with an audit trail (scenario 75, 86).

### 2. Actors and permissions
`reports.export` **and** the view permission of the underlying report (for example `reports.view.team` for RPT-03), with the same scope. Having export alone grants nothing.

### 3. Wireframe
```text
 [ExportButton v]  -> menu: CSV | PDF (P2, disabled with tooltip "Coming soon")
 Small result (<= 50,000 rows):   file downloads immediately
 Large result:
 +------------------------------------------------+
 | Export queued                                  |
 | Utilization 2026-01-01 - 2026-12-31 (CSV)      |
 | Status: Running  [#####-----] 48%              |
 | You will be notified (bell) when it is ready.  |
 |                      ( Close )                 |
 +------------------------------------------------+
 Notification centre item: "Your export is ready"  [Download] (valid 24 h)
```

### 4. Flow
```mermaid
sequenceDiagram
  participant U as User
  participant API
  participant Q as ReportQuery
  participant F as IReportFormatter
  participant J as ExportJob
  U->>API: POST /reports/{key}/export {format, params}
  API->>API: check reports.export + view permission + scope + rate limit
  alt not allowed
    API-->>U: 403
  else allowed
    API->>Q: count rows
    alt rows <= 50000
      Q->>F: stream rows (CSV)
      F-->>U: 200 file stream
    else rows <= 1000000
      API->>J: enqueue job (owner, params, scope snapshot)
      API-->>U: 202 {jobId}
      J->>F: write file to storage
      J-->>U: notification EXPORT_READY
      U->>API: GET download
      API->>API: re-check owner + permissions
      API-->>U: file
    else
      API-->>U: 422 EXPORT_TOO_LARGE
    end
  end
```

### 5. Business rules and validations
1. Formats are `IReportFormatter` implementations keyed by `ExportFormat` enum: `Csv` (P1), `Json` (API consumers, same pipeline), `Pdf` (P2, QuestPDF, same `ReportResult` input). New format = new class, no service change.
2. **Export equals screen:** the export consumes the same `ReportResult` object the screen uses (same query, same filters, same strategy key). Totals in file must equal totals on screen. Test enforced.
3. CSV format: UTF-8 **with BOM** (Excel), CRLF, RFC 4180 quoting, header row with stable English column names, hours as decimals with `.` and 2 dp, percentages 1 dp, dates `yyyy-MM-dd`, empty cell for null/N/A, one table per file.
4. **CSV injection defence:** any text cell starting with `=`, `+`, `-`, `@`, tab or CR is prefixed with `'`. Applied to every free-text field (task titles, names, notes) but not to numbers.
5. Filename `worklens-{report}-{from}_{to}-{yyyyMMddHHmm}.csv` (UTC stamp). `Content-Disposition` sanitised.
6. Sync threshold 50,000 rows, streaming (`IAsyncEnumerable`, no full buffering). Above that: async job; hard cap 1,000,000 rows -> `EXPORT_TOO_LARGE`.
7. Async job stores `ownerId`, params, strategy key, a snapshot of scope **inputs** (permission set version); download re-checks that the owner still holds the permissions and returns 403 otherwise. Files expire after 24 h (`EXPORT_EXPIRED`, 410) and are deleted by a background job (PLT-08). Only the owner can download (`EXPORT_NOT_OWNER` -> 404).
8. Rate limit: 10 exports per 10 minutes per user (PLT-10), `RATE_LIMITED` with `Retry-After`. Max 3 concurrent running jobs per user (`EXPORT_CONCURRENCY_EXCEEDED`).
9. Every export (sync or async request) writes an audit business event `ReportExported` with report key, params, format, row count, actor.
10. PDF (P2) is paged landscape, repeats header and filters on each page, includes footer "Generated by WorkLens, strategy X, <timestamp>".
11. Export of a report with partial data carries a `# partial` note in the filename suffix `-partial` and a final footer line only in PDF; CSV stays machine-clean.

### 6. UI states
Loading: button spinner and disabled; Empty: Export is disabled when there are no rows ("Nothing to export"); Error: toast with traceId; Forbidden: [ExportButton] hidden by [PermissionGate] when `reports.export` is missing; Partial: async job card with progress; failed job shows Retry.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/reports/{reportKey}/export | `reports.export` + report view permission | `{format, params{...same as the report's query}}` | 200 file stream, or 202 `{jobId,statusUrl}` | EXPORT_FORMAT_UNSUPPORTED, EXPORT_TOO_LARGE, RATE_LIMITED, EXPORT_CONCURRENCY_EXCEEDED, SCOPE_FORBIDDEN, RANGE_TOO_LARGE |
| GET | /api/v1/reports/exports/{jobId} | `reports.export` | - | `{status: Queued|Running|Succeeded|Failed|Expired, progressPct, rowCount}` | RESOURCE_NOT_FOUND |
| GET | /api/v1/reports/exports/{jobId}/download | `reports.export` + view permission | - | file | EXPORT_EXPIRED, FORBIDDEN, RESOURCE_NOT_FOUND |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| RPT-S88 | Given a utilization report, when exported to CSV, then totals row equals the on-screen totals and strategyKey is stated | Integration |
| RPT-S89 | Given a task title `=HYPERLINK("x")`, when exported, then the cell starts with `'` | Unit |
| RPT-S90 | Given a name with comma, quote and newline, then RFC 4180 quoting round-trips through a CSV parser | Unit |
| RPT-S91 | Given a CSV, then it starts with the UTF-8 BOM, uses CRLF, dates are ISO, null cells are empty | Unit |
| RPT-S92 | Given 49,999 rows, then 200 streamed response; 50,001 rows then 202 with jobId | Integration |
| RPT-S93 | Given 1,000,001 rows, then 422 EXPORT_TOO_LARGE | Integration |
| RPT-S94 | Given a user with reports.export but without the report's view permission, then 403 | Integration |
| RPT-S95 | Given a manager exporting utilization for another team, then 403 SCOPE_FORBIDDEN and no file | Integration |
| RPT-S96 | Given the 11th export within 10 minutes, then 429 RATE_LIMITED with Retry-After | Integration |
| RPT-S97 | Given another user's jobId, then download returns 404 | Integration |
| RPT-S98 | Given a job older than 24 h, then 410 EXPORT_EXPIRED and the file is deleted by the cleanup job | Integration |
| RPT-S99 | Given the owner lost reports.view.team after queuing, then download returns 403 | Integration |
| RPT-S100 | Given a PDF request in P1, then 422 EXPORT_FORMAT_UNSUPPORTED | Unit |
| RPT-S101 | Given an export, then an audit event ReportExported exists with row count | Integration |
| RPT-S102 | Given a user without reports.export, then the ExportButton is not rendered | Component |
| RPT-S103 | Given a queued job, then the UI shows progress and, when ready, the notification links to the download | E2E |

---

## Notes for the catalog owner (also reported to the coordinator)
- **Reporting history is in scope now**: effective-dated reporting lines (decision B4) replace the earlier current-assignment limitation, so a transfer does not move old hours to the new manager's former view, and the former manager keeps the period they managed.
- RPT-02 needs a **project** scope but the permission catalog only defines team scope for `reports.view.team`; the rule above (owner sees all, non-owner member sees team rows, `partial=true`) is an assumption.
