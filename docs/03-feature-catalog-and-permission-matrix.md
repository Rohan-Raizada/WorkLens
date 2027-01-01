# 03. Feature Catalog

Single source of truth for **what** gets built. Every feature has an ID. The ID is used in the per-feature specs (`docs/features/`), in test names and traits, in commit messages, and on the board.

- **Priority:** P1 = MVP (must ship), P2 = release 2, P3 = later.
- **Roles:** `DEV` Developer, `MGR` Manager, `ADM` Admin/HR, `REV` Reviewer (read-only) are **working names used in this catalog to describe who does what**. In the running system roles are created and edited by administrators (EMP-08); a new database starts with these four as editable roles. `ALL` = any signed-in user.
- **Layer:** BE = backend work, FE = frontend work, X = cross-cutting.

## 1. Modules and features

**First release status** (last column of each table). **Done:** every spec scenario has a passing test. **Nearly:** one to three scenarios still need code. **Partial:** more is missing; the text names the main gap. **Not built:** not in this release. **Not checked:** not reviewed. Apart from **Done**, this comes from reading the code, so treat it as a close estimate. A different error code from the spec counts as a gap.

Possible problems found while reading, not yet confirmed by a test: the previous user's data may show after switching users (AUTH-06); a deactivated user may keep limited access until the token expires (PLT-01); an assignee can cancel or reopen a task (TSK-05); resolving two blockers at once can leave a task blocked (BLK-04); cancelling an event twice notifies twice (EVT-06).

### AUTH: Authentication and session

| ID | Feature | Roles | Pri | Notes | First release |
|---|---|---|---|---|---|
| AUTH-01 | Email and password login, JWT access token | ALL | P1 | Short-lived access token (15 min), refresh token in httpOnly cookie | Nearly: temporary password expiry, sign-in audit |
| AUTH-02 | Token refresh with rotation, logout, revoke all sessions | ALL | P1 | Reuse of an old refresh token revokes the whole token family | Partial: session revoke, sign out of all devices |
| AUTH-03 | Forgot and reset password by emailed one-time link | ALL | P1 | Token hashed in DB, 30 min expiry, single use | Partial: older link still works, reset switch and audit, "password changed" mail |
| AUTH-04 | Change password; forced change on first login | ALL | P1 | Password policy from settings | Nearly: common password list |
| AUTH-05 | Account lockout and login throttling | ALL | P1 | 5 failures locks for 15 min; generic error text (no user enumeration) | Nearly: account lock mail and audit |
| AUTH-06 | Route guards and permission-aware navigation | ALL | P1 | FE: menu, routes and buttons are driven by permissions, not role names | Partial: offline and error screens, draft guard |
| AUTH-07 | Self sign-up with Admin/HR approval (off by default) | public; approval `employees.manage` | P2 | A request is not an account until approved | Not built |

### EMP: Employees and teams

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| EMP-01 | Employee directory: search, filter, sort, paginate | ADM, MGR (own team), REV | P1 | Nearly: error codes differ from spec |
| EMP-02 | Create employee account with a temporary password (admin or HR); the user signs in and changes it | ADM / HR (`employees.manage`) | P1 | Partial: temporary password expiry, office restriction |
| EMP-03 | Edit, deactivate and reactivate employee | ADM | P1 | Partial: deactivation reason and task reassignment |
| EMP-04 | Assign role(s) and reporting manager | ADM | P1 | Partial: former manager access, backdated manager change |
| EMP-05 | Teams: CRUD and membership | ADM | P1 | Done |
| EMP-06 | My profile (view, edit limited fields, change avatar) | ALL | P1 | Partial: photo error codes |
| EMP-07 | Bulk import employees from CSV with a dry-run preview | ADM | P3 | Not checked |
| EMP-08 | Roles and permissions management (role editor): create, edit, clone, delete roles; pick permissions; templates | ADM (`roles.manage`) | P1 | Partial: role templates |

### PRJ: Projects

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| PRJ-01 | Project list with filters (status, type, mine) | ALL | P1 | Partial: filters and sorting |
| PRJ-02 | Create and edit project | MGR, ADM | P1 | Partial: type lock, end date warning |
| PRJ-03 | Manage project members | MGR, ADM | P1 | Partial: notification and audit on add |
| PRJ-04 | Status lifecycle: Planned, Active, On Hold, Completed, Archived | MGR, ADM | P1 | Partial: open task check when completing, notifications |
| PRJ-05 | Project overview: progress, effort, estimate vs actual, blockers | MGR, ADM, REV, members | P1 | Partial: overrun, effort by member |

### TSK: Tasks (work items)

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| TSK-01 | Task list with filters, saved views, pagination | ALL (scoped) | P1 | Partial: saved views, filters |
| TSK-02 | Kanban board (drag between valid statuses) | ALL (scoped) | P2 | Not built |
| TSK-03 | Create and edit task | DEV (own projects), MGR | P1 | Partial: category, sub-tasks, edit conflicts |
| TSK-04 | Assign and reassign | MGR; DEV may self-assign if allowed by setting | P1 | Partial: assignment limits for managers |
| TSK-05 | Status transitions with rule checks and history | DEV (assignee), MGR | P1 | Partial: status rules for assignees |
| TSK-06 | Sub-tasks and task links (blocks, relates to) | DEV, MGR | P2 | Not built |
| TSK-07 | Task detail: logs, blockers, history, estimate vs actual | ALL (scoped) | P1 | Partial: log visibility, tabs |
| TSK-08 | Quick-create a task from the log screen | DEV | P1 | Not built |
| TSK-09 | Task comments | DEV, MGR | P3 | Not checked |

### LOG: Work logs

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| LOG-01 | Add a log (task log or activity log) | DEV | P1 | Partial: log without a project, start and end times |
| LOG-02 | Day view: edit and soft-delete within the edit window | DEV | P1 | Partial: edit conflict check |
| LOG-03 | Weekly grid entry (tasks x days) | DEV | P1 | Partial: save the whole week at once |
| LOG-04 | Copy previous day or week | DEV | P2 | Not built |
| LOG-05 | Recurring meeting templates (stand-up, planning, retro) | DEV, ADM (shared templates) | P2 | Not built |
| LOG-06 | Start/stop timer | DEV | P3 | Not built |
| LOG-07 | Missing-log indicators and reminders | DEV, MGR | P1 | Partial: missing-log list, manual reminder |
| LOG-08 | Weekend/holiday work flagging and comp-off eligibility | DEV, MGR | P2 | Not checked |

### CFG: Configuration

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| CFG-01 | Work categories CRUD (activate/deactivate, never hard delete; optional purpose tag) | ADM (`categories.manage`) | P1 | Partial: reorder, suggested set |
| CFG-02 | Activity types CRUD with flags (CountsAsWork, Mandatory, NonBillable) | ADM (`activitytypes.manage`) | P1 | Partial: log snapshot of "mandatory" |
| CFG-03 | Application settings: daily hour limit and warning, edit window, escalation days, hours per day, week start, password policy | ADM | P1 | Partial: hours per day, week start |
| CFG-04 | Offices and working calendar (week-offs per office); the first office is required before time can be logged | ADM (`offices.manage`) | P1 | Partial: office-scoped HR roles |
| CFG-05 | Leave types with rules and yearly entitlements (data, not an enum) | ADM (`leavetypes.manage`) | P1 | Partial: behaviour lock, suggested set |
| CFG-06 | Blocker types (data, not an enum) | ADM (`blockertypes.manage`) | P1 | Nearly: default owner team |
| CFG-07 | First-run setup checklist and suggested sets (replaces seeding of reference data) | any holder of a setup permission | P1 | Partial: suggested setup sets |
| CFG-08 | Feature switches: self sign-up, company events, leave, blockers, timesheet approval | ADM (`settings.manage`) | P2 | Not checked |

### EVT: Company events

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| EVT-01 | Events calendar and list | ALL | P1 | Partial: calendar view |
| EVT-02 | Create and edit event (type, time, mandatory, eligibility) | ADM | P1 | Partial: draft and publish, sessions |
| EVT-03 | Register and opt out | DEV, MGR | P1 | Partial: overlap and deadline checks |
| EVT-04 | Mark attendance (self check-in or organizer bulk marking) | DEV, ADM | P1 | Partial: check-in window, bulk attendance |
| EVT-05 | Auto-create activity logs for attendees | X (BE) | P1 | Partial: locked weeks, reconcile |
| EVT-06 | Cancel and reschedule with log clean-up and notifications | ADM | P1 | Partial: cancel reason and preview |
| EVT-07 | Participation roles: Participant, Organizer, Performer, Volunteer | ADM | P2 | Not built |

### LVE: Leave and holidays

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| LVE-01 | Holiday calendar admin (per office and year) | ADM | P1 | Partial: refund leave for a new holiday |
| LVE-02 | Apply for leave (full day, half day, range) | DEV, MGR | P1 | Partial: half-day choice, date limits |
| LVE-03 | Approve or reject leave | MGR | P1 | Partial: balance re-check on approval |
| LVE-04 | Leave balance | ALL | P2 | Not checked |
| LVE-05 | Expected-hours calculator (shared service used by logs, timesheets, reports) | X (BE) | P1 | Partial: reason codes, part-time hours |
| LVE-06 | Comp-off earn and use | DEV, MGR | P3 | Not checked |

### BLK: Blockers

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| BLK-01 | Raise blocker (type, severity, owner) | DEV | P1 | Partial: external owners, follow-up date |
| BLK-02 | Blocker list and board with ageing | ALL (scoped) | P1 | Partial: board view, paging |
| BLK-03 | Auto-escalation of aged blockers (background job) | X (BE) | P1 | Partial: who is notified, user time zone |
| BLK-04 | Resolve blocker with note; restore task status | DEV, MGR | P1 | Partial: concurrent resolve, audit |
| BLK-05 | One blocker linked to many tasks; dependency auto-resolve | DEV, MGR | P2 | Not built |

### TMS: Timesheets

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| TMS-01 | Weekly timesheet view and submit | DEV | P1 | Partial: daily completeness, recall |
| TMS-02 | Approve or return with comments | MGR | P1 | Partial: returned state and history |
| TMS-03 | Lock on approval; unlock by manager with reason | MGR | P1 | Partial: unlock reason and history |
| TMS-04 | Correction request on an approved week | DEV | P2 | Not checked |

### RPT: Reports

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| RPT-01 | Weekly summary | DEV (own), MGR (team), REV | P1 | Partial: detail in the weekly report |
| RPT-02 | Project-wise report | MGR, ADM, REV | P1 | Partial: effort and variance |
| RPT-03 | Utilization report | MGR, ADM, REV | P1 | Partial: full utilisation report |
| RPT-04 | Blocker report | MGR, ADM, REV | P2 | Not checked |
| RPT-05 | Review pack for one employee | MGR, REV | P2 | Not checked |
| RPT-06 | Event participation report | ADM, REV | P2 | Not checked |
| RPT-07 | Export (CSV P1, PDF P2) | per report | P1 | Partial: export audit, limits, totals |

### DSH, NTF, ADT: Dashboards, notifications, audit

| ID | Feature | Roles | Pri | First release |
|---|---|---|---|---|
| DSH-01 | Developer dashboard | DEV | P1 | Partial: expected hours and percentage |
| DSH-02 | Manager dashboard | MGR | P1 | Partial: team utilisation, reminders |
| DSH-03 | Admin dashboard | ADM | P2 | Not checked |
| DSH-04 | Reviewer organisation dashboard | REV | P2 | Not checked |
| NTF-01 | In-app notification centre | ALL | P1 | Partial: dedup, polling, cleanup |
| NTF-02 | Email notifications through a transactional outbox | X (BE) | P1 | Partial: retry schedule, dead letters, templates |
| NTF-03 | Notification preferences | ALL | P3 | Not built |
| ADT-01 | Audit log viewer with filters | ADM, REV | P2 | Not checked |
| ADT-02 | Audit capture on every write (who, what, old value, new value) | X (BE) | P1 | Partial: changed fields only, failed sign-in, purge |

### PLT: Platform (cross-cutting, no screen)

| ID | Capability | Pri | First release |
|---|---|---|---|
| PLT-01 | Permission-based RBAC engine (roles map to permissions; checks are on permissions only) | P1 | Partial: deny by default |
| PLT-02 | Global exception handling, RFC 9457 ProblemDetails, stable error codes | P1 | Done |
| PLT-03 | Request validation pipeline (FluentValidation) | P1 | Partial: request validation pipeline |
| PLT-04 | Structured logging with correlation ID | P1 | Partial: log masking |
| PLT-05 | Generic paging, sorting and filtering (specification pattern) | P1 | Nearly: table filters in the page address |
| PLT-06 | Soft delete and optimistic concurrency (`rowversion`) | P1 | Partial: edit conflicts on tasks and logs |
| PLT-07 | Dates: store UTC instants plus `DateOnly` work dates; per-office time zones | P1 | Partial: office time zones |
| PLT-08 | Background jobs (escalation, reminders, outbox dispatch) | P1 | Partial: job clustering and health |
| PLT-09 | Caching of configuration and permission sets | P2 | Not checked |
| PLT-10 | Rate limiting (login, password reset, exports) | P1 | Partial: per-account sign-in limit |
| PLT-11 | Health checks (liveness and readiness) | P1 | Nearly: migration and mail health checks |
| PLT-12 | API versioning and OpenAPI | P1 | Partial: API versioning and docs |
| PLT-13 | CI/CD pipeline with quality gates | P1 | Partial: coverage, deployment |
| PLT-14 | Migrations and a minimal seed (permission catalog, System Administrator role, editable starter roles, bootstrap admin); business reference data is created in the UI | P1 | Partial: seeding modes |
| PLT-15 | i18n-ready text (message keys, no hard-coded UI strings) | P2 | Not checked |
| PLT-16 | Accessibility (WCAG 2.2 AA) | P1 | Partial: accessibility |
| PLT-17 | Security hardening (CORS, security headers, secrets, dependency scanning) | P1 | Partial: some security headers |
| PLT-18 | Data retention, export and anonymisation on employee exit | P3 | Not built |

## 2. Permission catalog (RBAC)

Authorisation is by **permission**. The list of permissions is fixed in code (endpoints check them). **Roles are bundles of permissions that administrators create and edit in the Roles screen (EMP-08) and that are stored in the database.** A new database holds the protected System Administrator (all permissions) and four editable starter roles, filled from the DEV, MGR, ADM and REV columns below. A user holds one role, and its permissions are the effective permissions. Data scoping (own, team, project, all) is applied on top of the permission in a query filter.

| Permission code | DEV | MGR | ADM | REV | Scope |
|---|---|---|---|---|---|
| `employees.view` | | team | all | all | team/all |
| `employees.manage` | | | yes | | all |
| `roles.manage` | | | yes | | all |
| `teams.manage` | | | yes | | all |
| `profile.edit` | yes | yes | yes | yes | self |
| `projects.view` | member | member+team | all | all | member/all |
| `projects.manage` | | own | yes | | own/all |
| `projects.members.manage` | | own | yes | | own/all |
| `tasks.view` | scoped | scoped | all | all | project |
| `tasks.manage` | own projects | own projects | | | project |
| `tasks.assign` | self (if setting on) | team | | | team |
| `tasks.transition` | assignee | team | | | assignee/team |
| `worklogs.create` | yes | yes | yes | | self |
| `worklogs.view` | self | team | all | all | self/team/all |
| `worklogs.edit` | self (window) | self (window) | self (window) | | self |
| `categories.manage` | | | yes | | all |
| `activitytypes.manage` | | | yes | | all |
| `settings.manage` | | | yes | | all |
| `offices.manage` | | | yes | | all |
| `leavetypes.manage` | | | yes | | all |
| `blockertypes.manage` | | | yes | | all |
| `events.view` | yes | yes | yes | yes | all |
| `events.manage` | | | yes | | all |
| `events.register` | yes | yes | yes | | self |
| `events.attendance.mark` | self | | yes | | self/all |
| `holidays.manage` | | | yes | | all |
| `leaves.apply` | yes | yes | yes | | self |
| `leaves.approve` | | team | no approver | | direct reports (next one up if the manager cannot); Admin/HR only where nobody up the line can |
| `leaves.uncounted` | | | | | self; for lead roles: no leave balance and no comp-off. Not given to any starter role |
| `blockers.raise` | yes | yes | yes | | self |
| `blockers.view` | scoped | team | all | all | scoped |
| `blockers.resolve` | own | team | | | own/team |
| `timesheets.submit` | yes | yes | yes | | self |
| `timesheets.approve` | | team | no approver | | direct reports (next one up if the manager cannot); Admin/HR only where nobody up the line can |
| `timesheets.unlock` | | team | | | team |
| `reports.view.self` | yes | yes | yes | | self |
| `reports.view.team` | | yes | | | team |
| `reports.view.all` | | | yes | yes | all |
| `reports.export` | yes | yes | yes | yes | per report |
| `audit.view` | | | yes | yes | all |
| `notifications.view` | yes | yes | yes | yes | self |

The permission codes live in one place (`Permissions` constants in the backend, generated to a TypeScript file for the frontend) so the two sides cannot drift.

## 3. Screen inventory (what gets a wireframe)

| Screen | Route | Features |
|---|---|---|
| Login, Forgot, Reset, Change password | `/login`, `/forgot-password`, `/reset-password`, `/change-password` | AUTH-01..05 |
| App shell (sidebar, header, notifications bell, role-aware menu) | all | AUTH-06, NTF-01 |
| Employee list, form, detail; Teams; My profile; Roles list and role editor | `/employees`, `/teams`, `/profile`, `/admin/roles` | EMP-01..08 |
| Projects list, form, detail (overview, members, tasks, report tabs) | `/projects` | PRJ-01..05 |
| Tasks list, board, form, detail | `/tasks` | TSK-01..09 |
| My Day (log entry and day view), Weekly grid | `/logs`, `/logs/week` | LOG-01..08 |
| Setup checklist, Settings, Categories, Activity types, Offices, Leave types, Blocker types | `/admin/setup`, `/admin/*` | CFG-01..07 |
| Events calendar, list, form, detail and attendance | `/events` | EVT-01..07 |
| Holidays, Leave apply, Leave approvals, Balance | `/leave`, `/admin/holidays` | LVE-01..06 |
| Blockers list, board, raise, resolve | `/blockers` | BLK-01..05 |
| Timesheet week, approvals queue | `/timesheets` | TMS-01..04 |
| Reports hub and each report | `/reports/*` | RPT-01..07 |
| Dashboards (four variants) | `/` | DSH-01..04 |
| Notification centre | `/notifications` | NTF-01, 03 |
| Audit log | `/admin/audit` | ADT-01 |
| 403, 404, 500, session-expired | | AUTH-06, PLT-02 |

## 4. Specification template (used in `docs/features/`)

Each feature spec contains: purpose; actors and permissions; wireframe; flow diagram; business rules and validations; UI states (loading, empty, error, forbidden, offline/stale); API endpoints with permission; data touched; **scenario table** (ID, Given/When/Then, test layer). The scenario table is the contract for the test suite: no scenario may exist without at least one test that carries its ID, and CI checks it (see `05-testing-strategy-and-quality-gates.md`).


### Scope notes (added)
- **Hierarchy:** every `team` scope in this matrix means the whole reporting tree below the caller (direct and indirect) plus led teams, with effective-dated history (decision B4).
- **Office scope:** a role may be assigned organization-wide or to chosen offices; per-office permissions honour it, organization-level permissions never do (decision B12, CFG-04 addendum).
- **Task completion** needs no review step (decision B6); Admin/HR log time like everyone else (decision A5).
