# DSH: Dashboards (DSH-01 .. DSH-04)

Four landing pages at `/`. They are **compositions of widgets**: each widget has its own permission, scope and data source, and fails independently. The "variant" (developer, manager, admin, reviewer) is only a default layout; a user sees the variants whose gate permissions they hold, so a manager gets both Manager and Developer tabs.

## Module conventions

### Metrics come from one place
Dashboards **never re-implement report arithmetic**. Utilization, expected hours, missing-day detection, completion and blocker age call the same domain services that RPT uses (`IWorkMetricsService`, definitions in reports.md section 0). A test asserts a dashboard number equals the matching report number.

### Period rules
- "Today" is the **viewer's office-local date**. The week starts per `calendar.weekStart`. All "this week" numbers are **week-to-date** (week start .. today), so a Monday morning does not show 0% against a full-week denominator: expected and available hours count only elapsed days.
- Dashboards never show future logs; "upcoming" lists look forward 7 days (events) from today.

### Variant gates and landing choice
| Variant | Gate (all required) | Default for |
|---|---|---|
| Developer | `worklogs.create` + `reports.view.self` | DEV |
| Manager | `reports.view.team` | MGR |
| Admin | `reports.view.all` + `employees.manage` | ADM |
| Reviewer | `reports.view.all` | REV |

`GET /dashboards` returns the variants the caller qualifies for, in precedence order Admin, Manager, Reviewer, Developer; the first is the landing page and the rest become [Tabs]. Assumption: the catalog has no `dashboard.*` permission, so gates are derived from existing codes (see cross-module notes).

### Section envelope (partial data)
```json
{ "variant": "manager", "generatedUtc": "...", "sections": {
    "teamUtilization": { "status": "Ok", "data": {} },
    "pendingApprovals": { "status": "Error", "errorCode": "SECTION_FAILED", "traceId": "..." },
    "agedBlockers": { "status": "Timeout" } } }
```
`status` is `Ok | Error | Timeout`. A widget the caller lacks the permission for is **omitted**, not returned as forbidden. Each widget has a 3 s timeout and runs in parallel (`Task.WhenAll`); one failure never fails the response. The page returns 200 unless authentication or the variant gate fails.

### Caching
Per `(userId, variant, permissionSetVersion)` for 60 s in memory (PLT-09). Mutations that matter to the viewer (log saved, blocker raised) invalidate via the same key from the application layer so the user sees their own change immediately. A refresh button sends `Cache-Control: no-cache`, limited to one bypass per 10 s per user.

### Shared components
[PageHeader], [StatCard], [BarChart], [DonutChart], [DataTable], [EmptyState], [PermissionGate], [Tabs], [WidgetCard] (card with title, body, per-widget loading/error/retry), [StatusBadge], [DateRangePicker] (reviewer only), [Skeleton].

### Common UI states (every widget)
| State | Behaviour |
|---|---|
| Loading | [Skeleton] inside the [WidgetCard]; other widgets render as they arrive |
| Empty | Widget-specific [EmptyState] (a positive message where appropriate: "No open blockers") |
| Error / Timeout | Card shows "Could not load" + Retry (refetches the whole variant, cache bypass) and the traceId in a tooltip |
| Forbidden | Widget not rendered; variant tab not shown; direct URL to a variant without the gate shows the 403 page |
| Partial | Remaining widgets stay usable; a slim banner "2 widgets unavailable" |

Common error codes: `UNAUTHENTICATED`, `FORBIDDEN`, `DASHBOARD_VARIANT_UNKNOWN`, `SECTION_FAILED` (inside a section).

### API (all four)
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/dashboards | authenticated | - | `{variants[], default}` | - |
| GET | /api/v1/dashboards/{variant} | variant gate (table above) | reviewer only: `weeks` (4, 8, 13), `teamId?` | section envelope | DASHBOARD_VARIANT_UNKNOWN, FORBIDDEN |

---

## DSH-01 Developer dashboard

### 1. Purpose
Answers "what do I need to do today?": today's logs, week progress, my tasks by status, my blockers, upcoming events, and days I forgot to log.

### 2. Actors and permissions
Gate `worklogs.create` + `reports.view.self`. Widgets: `worklogs.view` (self), `tasks.view`, `blockers.view` (scoped to self), `events.view`, `timesheets.submit`. Data scope: **self** only.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Good morning, Asha - Wed 9 Dec 2026                [ + Add log ]      |
+------------------------------------------------------------------------------------+
| [StatCard] Today        [StatCard] This week (to date)  [StatCard] Timesheet       |
|  5.50 h of 8.00 h        21.5 h of 24.0 h  89.6%         Draft - submit by Mon     |
|  [##########-----]       [#############--]                ( Submit week )           |
+------------------------------------------------------------------------------------+
| Today's logs [WidgetCard]                    | Missing logs [WidgetCard]           |
|  09:00 Fix invoice rounding        3.00 h    |  ! Mon 7 Dec   0.00 of 8.00 h  Fill |
|  13:00 Stand-up (activity)         0.50 h    |  ! Tue 8 Dec   5.00 of 8.00 h  Fill |
|  15:00 Code review PR-88           2.00 h    |  (edit window: 7 days)              |
|  ( + Add log )                               |                                     |
+---------------------------------------------+--------------------------------------+
| My tasks by status [BarChart]                | Open blockers [WidgetCard]           |
|  Todo 4 ###  In progress 3 ##  Blocked 1 #   |  API-42 ACCESS High  age 3d  Open    |
|  In review 2 ##  Overdue 1 (!)               |  Due soon: Fix rounding (tomorrow)   |
+---------------------------------------------+--------------------------------------+
| Upcoming events (7 days) [DataTable]                                               |
|  Thu 10 Dec 15:00  Learn and Code: Clean Architecture  Optional  [Register]        |
|  Fri 11 Dec 10:00  Town hall                           Mandatory Registered        |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[Open /] --> B[GET /dashboards, pick default variant]
  B --> C[GET /dashboards/developer]
  C --> D{cache hit?}
  D -- yes --> G[Return envelope]
  D -- no --> E[Run widget queries in parallel, 3s timeout each]
  E --> F[Compose envelope, cache 60s]
  F --> G
  G --> H{section status}
  H -- Ok --> I[Render widget]
  H -- Error or Timeout --> J[Card error + Retry]
  I --> K[Action: add log / register / submit / fill missing]
  K --> L[Mutation succeeds, cache key evicted, refetch]
```

### 5. Business rules and validations
1. **Today:** logs for the local date, total minutes, expected today from LVE-05. If expected = 0 (holiday, week-off, full leave) the card says "No work expected today" and the progress bar is hidden.
2. **Week to date:** `logged` vs `expected` where expected sums elapsed days (week start through today) minus approved leave. `pct = logged / expected x 100`, 1 dp; expected = 0 -> pct null "N/A". Upper display cap on the bar is 100% but the number is not capped.
3. **Tasks by status:** tasks where the user is the assignee, counts per `ProjectTaskStatus`; `CANCELLED` and `COMPLETED` older than 14 days excluded. "Overdue" = due date before today and status not Completed/Cancelled. "Due soon" = due within 2 days.
4. **Open blockers:** open blockers raised by the user or on their tasks, newest first, max 5, with age days; "View all" links to BLK-02.
5. **Upcoming events:** events in the next 7 days the user is eligible for, with registration state (Not registered, Registered, Opted out) and a Register action only if `events.register`. Overlap with an already registered event disables Register with reason `EVENT_OVERLAP`.
6. **Missing logs:** working days (Expected > 0 after leave, not holiday/week-off), strictly before today, within `min(editWindowDays, 14)` days, with `Logged < Expected`. Today never counts. Days in an approved (locked) timesheet are excluded because they can no longer be filled. Each row links to My Day for that date.
7. **Timesheet card:** status of the current week (`Draft | Submitted | Returned | Approved | Locked`), "Submit week" enabled only when TMS-01's submit rule holds (otherwise disabled with the first failing reason). Returned shows the manager's comment.
8. Warnings: if logged today exceeds `worklog.dailyHourWarning` show an amber chip "Over 10 h".
9. All quantities show hours with 2 dp, percentages 1 dp (RPT 0.1).
10. Performance: whole variant p95 under 600 ms uncached, under 50 ms cached.

### 6. UI states
Per module table. Specific empties: no logs today -> "Nothing logged yet" with Add log; no tasks -> "No tasks assigned"; no blockers -> "No open blockers"; no missing days -> "You are up to date" (positive).

### 7. API
See common API table: `GET /api/v1/dashboards/developer`. Sections: `today`, `weekProgress`, `tasksByStatus`, `openBlockers`, `upcomingEvents`, `missingLogs`, `timesheet`, `dueSoon`.

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| DSH-S01 | Given a developer with 5.5 h logged today and 8 h expected, then today shows 5.50 of 8.00 | Unit |
| DSH-S02 | Given today is a holiday, then expected = 0, "No work expected today" is shown and no division occurs | Unit |
| DSH-S03 | Given Monday morning with nothing logged, then week-to-date expected counts only Monday and pct is computed against that | Unit |
| DSH-S04 | Given the week's expected = 0 (full-week leave), then pct is null and the UI shows N/A | Unit |
| DSH-S05 | Given unlogged Mon and Tue within the window, then both appear as missing; today is not listed | Unit |
| DSH-S06 | Given a missing day that is a half-day leave with 4 h logged of 4 h expected, then it is not missing | Unit |
| DSH-S07 | Given a missing day older than the edit window, or in an approved timesheet, then it is not listed | Integration |
| DSH-S08 | Given a developer's dashboard number for week logged hours, then it equals RPT-01 logged hours for the same week-to-date | Integration |
| DSH-S09 | Given another developer's tasks and blockers, then none appear (self scope) | Integration |
| DSH-S10 | Given the blockers query times out, then the response is 200, blockers section Timeout, others Ok | Integration |
| DSH-S11 | Given a new log saved, then the cache key is evicted and the next GET reflects it | Integration |
| DSH-S12 | Given a user without worklogs.create (an admin), then GET /dashboards/developer returns 403 | Integration |
| DSH-S13 | Given an upcoming event overlapping a registered one, then Register is disabled with the overlap reason | Component |
| DSH-S14 | Given a timesheet Returned with a comment, then the card shows the comment and a "Fix and resubmit" action | Component |
| DSH-S15 | Given one section errors, then only that card shows Retry and the others render | Component |

---

## DSH-02 Manager dashboard

### 1. Purpose
Shows the manager where the team stands this week: utilization, blocked and aged work, approvals waiting, who has not logged, and who is away.

### 2. Actors and permissions
Gate `reports.view.team`. Widgets: `timesheets.approve` (pending timesheets), `leaves.approve` (pending leave), `blockers.view` (team), `tasks.view`. Data scope: **team** (0.5 of reports.md): direct reports and members of led teams.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Team dashboard - Platform (8 people)   Week 7 - 13 Dec (to date)      |
+------------------------------------------------------------------------------------+
| [StatCard] Utilization  [StatCard] Blocked tasks  [StatCard] Approvals  [StatCard] Overruns
|   76.4%  [i]             3 (1 aged)                 4 timesheets, 2 leave   2 tasks  |
+------------------------------------------------------------------------------------+
| Utilization by member [BarChart]            | Needs your approval [DataTable]      |
|  Asha  ############ 83.4%                   |  Timesheet  Ravi N.  wk 30 Nov  2d   |
|  Ravi  #########    71.0%                   |  Timesheet  Mei L.   wk 30 Nov  1d   |
|  Mei   N/A (leave)                          |  Leave      Sam P.   14-15 Dec  3d   |
|                                             |  ( Review all )                      |
+---------------------------------------------+--------------------------------------+
| Blocked and aged [DataTable]                | Not logged (last 3 working days)     |
|  API-42 ACCESS  Asha  age 6 wd [Aged]       |  Ravi  Mon, Tue   Mei  Tue           |
|  ENV-9  ENVIRONMENT  Ravi  1 wd             |  ( Send reminder )                   |
+---------------------------------------------+--------------------------------------+
| Estimate overruns [DataTable]  Task | Assignee | Est | Actual | %                  |
| Away this week [WidgetCard]  Mei L. (leave all week)  Sam P. (Tue half day)        |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[GET /dashboards/manager] --> B[Resolve team scope to employee ids in SQL]
  B --> C[Parallel widgets with scope predicate]
  C --> D[Compose envelope with per-widget status]
  D --> E{Manager clicks Send reminder}
  E --> F[POST remind -> LOG-07 notification, rate limited]
  D --> G{Manager clicks Review all}
  G --> H[Navigate to TMS-02 / LVE-03 queues]
```

### 5. Business rules and validations
1. **Team utilization:** week-to-date, strategy-based, **ratio of summed parts** over the scoped employees (RPT 0.3). Employees with Available = 0 contribute nothing; if the whole team has none, N/A. The same call as RPT-03 with `from = week start`, `to = today`.
2. **Blocked tasks:** team tasks with an open blocker; "aged" per RPT 0.4 (working days of the owner's office vs `blocker.escalationWorkingDays`). Sorted aged first, then age.
3. **Approvals:** counts and top 5 oldest of timesheets `Submitted` and leave `Pending` for team members; rows show waiting days. Visible only with the respective approve permission; counts of one without the other are omitted.
4. **Not logged:** team members with a working day among the last 3 **completed** working days with `Logged = 0` (and Expected > 0). Excludes leave, holidays, not-employed days. "Send reminder" posts reminders through the same service as LOG-07, max once per employee per day (`REMINDER_ALREADY_SENT`).
5. **Overruns:** open (not completed or cancelled) team tasks with actual above 120% of estimate (strictly), max 5, sorted by overrun percent; tasks without an estimate are excluded.
6. **Away:** approved leave overlapping the current week and the next 7 days, for team members, with portion (full/half).
7. A manager sees **only their team**; another manager's members and org-wide numbers never appear. A manager with an empty team gets the "No team members yet" empty state, not an error.
8. A manager who is also on `Developer` variant sees their own data there, never mixed into team widgets (they are excluded from their own team set).
9. Performance: scope resolved once and reused by all widgets; p95 under 900 ms for a team of 50.

### 6. UI states
Per module table. Empty team: "No team members yet. Ask an admin to assign reports (EMP-04)". Pending approvals empty: "Nothing waiting for you".

### 7. API
`GET /api/v1/dashboards/manager`; sections `teamUtilization`, `blockedTasks`, `pendingApprovals`, `notLogged`, `overruns`, `away`. Action: `POST /api/v1/dashboards/manager/reminders` | `worklogs.view` (team) + `reports.view.team` | `{employeeIds[]}` (max 50) | `{sent, skipped[]}` | `REMINDER_ALREADY_SENT`, `SCOPE_FORBIDDEN`, `RATE_LIMITED`.

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| DSH-S16 | Given a team where A has 100% on 10 h available and B has 0% on 30 h, then team utilization = 25.0% (ratio of sums) | Unit |
| DSH-S17 | Given every member on leave all week, then team utilization is N/A | Unit |
| DSH-S18 | Given another manager's team, then none of their employees appear in any widget | Integration |
| DSH-S19 | Given a manager lacking timesheets.approve, then the pending-timesheets part is omitted but leave approvals still show | Integration |
| DSH-S20 | Given a blocker open 3 working days with escalation = 2 across a holiday that leaves 2 working days, then it is not aged | Unit |
| DSH-S21 | Given a task at exactly 120% of estimate, then it is not an overrun; 120.1% is | Unit |
| DSH-S22 | Given a member with Mon logged 0 but on approved leave, then they are not in "Not logged" | Unit |
| DSH-S23 | Given Send reminder twice on the same day for one employee, then the second returns that id in `skipped` with REMINDER_ALREADY_SENT | Integration |
| DSH-S24 | Given reminders for an employee outside the team, then 403 SCOPE_FORBIDDEN and none sent | Integration |
| DSH-S25 | Given the manager's own hours, then they do not influence team utilization | Unit |
| DSH-S26 | Given team utilization on the dashboard, then it equals RPT-03 for the same range and strategy | Integration |
| DSH-S27 | Given an empty team, then the empty state renders and the response is 200 | Component |
| DSH-S28 | Given the approvals widget, when Review all is clicked, then the approvals queue opens | E2E |

---

## DSH-03 Admin dashboard

### 1. Purpose
Organisation health for admin/HR: headcount movement, logging compliance, upcoming events and registrations, and configuration hygiene (missing holidays, failing emails).

### 2. Actors and permissions
Gate `reports.view.all` + `employees.manage`. Widgets: `events.view`, `holidays.manage` (config health), `audit.view` (email failures and sensitive actions). Scope: **all**. Priority P2.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Organisation overview                  Last completed week: 30 Nov - 6 Dec|
+------------------------------------------------------------------------------------+
| [StatCard] Active staff  [StatCard] Joined (30d)  [StatCard] Password change pending  [StatCard] Log compliance
|   122                     6                         3  [Resend]                 94.2%  |
+------------------------------------------------------------------------------------+
| Log compliance by team [BarChart]            | Upcoming events [DataTable]         |
|  Platform  ############ 98%                  |  18 Dec Learn&Code  64/120 reg      |
|  Mobile    ##########   91%                  |  20 Dec Town hall   mandatory 120   |
|  Data      #########    88% [LOW]            |  ( Manage events )                  |
+---------------------------------------------+--------------------------------------+
| Config health [WidgetCard]                  | System alerts [WidgetCard]           |
|  ! Pune: no 2027 holidays yet  [Fix]        |  Failed emails (7d): 2  [View]       |
|  Inactive categories in use: 1              |  Unlocks this week: 1 (Ravi N.)      |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[GET /dashboards/admin] --> B{reports.view.all and employees.manage?}
  B -- no --> X[403]
  B -- yes --> C[Parallel widgets, each gated by its own permission]
  C --> D[headcount, compliance, events, configHealth, alerts]
  D --> E[Envelope with statuses]
  E --> F[Deep links to EMP, EVT, LVE-01, ADT-01]
```

### 5. Business rules and validations
1. **Headcount:** active employees, joiners in the last 30 days (by join date), accounts with a password change pending (created but never signed in) with a Reset password action routed to EMP-02, deactivations in 30 days. Counts exclude seeded system users.
2. **Log compliance (last completed week):** `employee-days with Logged > 0 / employee-days with Expected > 0` x 100, 1 dp, per team and overall; Expected excludes leave, holidays, week-offs, not-employed days. Denominator 0 -> N/A. Teams below 90% flagged LOW (threshold constant `DashboardThresholds.LowCompliancePct`).
3. **Upcoming events:** next 30 days, max 5, with registered / eligible counts and mandatory flag.
4. **Config health:** for each active office, flags missing holidays for the **next calendar year** once today is after 1 October, and for the current year at any time if zero; counts inactive categories/activity types still used by logs of the last 30 days; employees without an office (data error).
5. **System alerts:** only with `audit.view`: failed/dead-lettered outbox emails in 7 days (NTF-02) and sensitive audit actions in 7 days (timesheet unlock, role change, deactivation) with actor names, max 5.
6. All org-wide numbers are aggregates of the same domain services as RPT; no raw SQL duplicates.
7. Cache 5 min for this variant (slow-moving data), evicted by employee-create and event-publish.
8. Deactivated employees are excluded from compliance but included in historical headcount movements.

### 6. UI states
Per module table. Empty: events "No events scheduled" with Create event CTA (`events.manage`); config health empty: "All good" (positive).

### 7. API
`GET /api/v1/dashboards/admin`; sections `headcount`, `compliance`, `upcomingEvents`, `configHealth`, `alerts`.

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| DSH-S29 | Given 94 of 100 expected employee-days logged, then compliance = 94.0% | Unit |
| DSH-S30 | Given a team where all days are leave or holiday, then compliance is N/A, no error | Unit |
| DSH-S31 | Given a team at 88%, then it is flagged LOW; at 90.0% it is not | Unit |
| DSH-S32 | Given 1 Nov and Pune has no next-year holidays, then config health lists Pune | Unit |
| DSH-S33 | Given a reviewer (reports.view.all only), when requesting the admin variant, then 403 | Integration |
| DSH-S34 | Given an admin without audit.view, then the alerts section is omitted | Integration |
| DSH-S35 | Given an employee created, then the cached admin variant is evicted and headcount increments | Integration |
| DSH-S36 | Given a mandatory event, then it is listed with eligible count and no registration cap | Integration |
| DSH-S37 | Given the page, when Fix is clicked on a config alert, then the holiday admin opens for that office | E2E |
| DSH-S38 | Given the alerts section times out, then other sections still render and the card shows Retry | Component |

---

## DSH-04 Reviewer organisation dashboard

### 1. Purpose
Read-only organisation, department and project view for management: utilization trend, where time goes, blockers and event participation, comparable across teams.

### 2. Actors and permissions
Gate `reports.view.all`. Read-only: the page has no mutation endpoints. Scope: **all**. Priority P2.

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Organisation dashboard (read-only)                                    |
| [FilterBar]  Period ( ) 4 weeks (o) 8 weeks ( ) 13 weeks   Team [ All v ]  [ExportButton v]
+------------------------------------------------------------------------------------+
| [StatCard] Utilization 74.9% | Available 9,840 h | Overtime 212 h | Aged blockers 9 |
+------------------------------------------------------------------------------------+
| Utilization trend [BarChart]  W43 W44 W45 W46 W47 W48 W49 W50                      |
|   ##  ###  ###  ##   ###  ###  ####  ###                                          |
| Time split [DonutChart]               | Utilization by team [BarChart]             |
|  Project 68% Learning 9% Company 7%   |  Platform ########## 82%                   |
|  Meeting 5% Leave 8% Unlogged 3%      |  Mobile   ########   71%    (strategy shown)|
+------------------------------------------------------------------------------------+
| Top blocker types [BarChart]          | Event participation [StatCard] 81.4% (90 d) |
| Projects at risk [DataTable] Project | Est | Actual | Var % | Open blockers          |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[Choose period and team] --> B[GET /dashboards/reviewer?weeks=8&teamId]
  B --> C{weeks in 4, 8, 13 and team valid?}
  C -- no --> X[422 VALIDATION_FAILED]
  C -- yes --> D[Weekly aggregates of last N completed weeks]
  D --> E[Parallel widgets]
  E --> F[Render read-only widgets, links to RPT reports]
```

### 5. Business rules and validations
1. `weeks` in `{4, 8, 13}`, default 8; period = the last N **completed** weeks (the in-progress week is excluded so partial weeks never distort a trend). `teamId` optional.
2. Trend: one bar per week, utilization by the configured strategy, ratio of summed parts per week (RPT 0.3); weeks with Available = 0 show a gap, not 0.
3. Time split: share of Scheduled across Project, Learning, CompanyActivity, Meeting, Other, Leave, Unlogged over the period; percentages are of Scheduled and sum to 100 within rounding (largest-remainder rounding so the donut adds to exactly 100.0).
4. Team comparison always displays Available hours next to the percentage (fair comparison, scenario 70) and the strategy key.
5. Blocker widget: top 5 types and count of aged blockers (RPT-04 definitions); projects at risk = active projects with actual above 120% of estimate or aged blockers, max 5.
6. Event participation = 90-day attendance rate (RPT-06 definition).
7. Every widget links to the full report with the same filters (drill-down); export through RPT-07 only.
8. The reviewer has no write permissions; any POST/PUT/DELETE under `/dashboards` returns 405.
9. Cache 5 min per `(variant, weeks, teamId)` (the data is the same for all reviewers).
10. p95 under 1.5 s uncached for 500 employees x 13 weeks.

### 6. UI states
Per module table. Empty (new org, no data): "Not enough data yet. Trends appear after the first completed week."

### 7. API
`GET /api/v1/dashboards/reviewer?weeks=&teamId=`; sections `kpis`, `utilizationTrend`, `timeSplit`, `teamComparison`, `blockers`, `eventParticipation`, `projectsAtRisk`.

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| DSH-S39 | Given weeks=8 on a Wednesday, then the period is the last 8 completed weeks and excludes the current one | Unit |
| DSH-S40 | Given a week with Available = 0 org-wide (office closed), then the trend shows a gap, not 0% | Unit |
| DSH-S41 | Given donut shares 33.34, 33.33, 33.33 after rounding, then largest-remainder rounding makes the displayed values add to 100.0 | Unit |
| DSH-S42 | Given weeks=5, then 422 VALIDATION_FAILED | Unit |
| DSH-S43 | Given a team filter, then every widget is restricted to that team and totals match RPT-03 for the same filter | Integration |
| DSH-S44 | Given a manager (team permission only), when requesting the reviewer variant, then 403 | Integration |
| DSH-S45 | Given a POST to /dashboards/reviewer, then 405 | Integration |
| DSH-S46 | Given two teams with different leave loads, then each shows its own Available alongside the percent | Component |
| DSH-S47 | Given a reviewer, then no create/edit/approve controls render anywhere on the page | Component |
| DSH-S48 | Given a widget drill-down click, then the report opens with the same period and team prefilled | E2E |
