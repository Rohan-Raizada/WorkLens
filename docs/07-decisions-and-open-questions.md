# 07. Decisions and Open Questions

The per-feature specs were written in parallel, and each author reported gaps or contradictions against the catalog. This file records how each is resolved. **Where the specs and the catalog disagree, this file wins**, and the catalog should be updated from it when implementation starts.

Status: **Adopted** = default chosen to keep the plan consistent, easy to change. **Confirm** = a business decision the product owner should confirm before the affected phase starts.

## A. Permission catalog changes

| # | Change | Status |
|---|---|---|
| A1 | Add codes: `offices.manage`, `tasks.comment`, `leaves.balance.view`, `notifications.manage`, `ops.outbox.manage`, `employees.export`, `templates.manage` (shared meeting templates), `timesheets.correction.request`, `timesheets.correction.decide` | Adopted |
| A2 | Reference-data reads (categories, activity types, offices, holidays, effective settings) use a named `Authenticated` policy, not a permission. This is the one allowed exception to "every endpoint has a permission", and the architecture test allow-lists it by name | Adopted |
| A3 | Dashboards are gated by derived permissions (developer: `worklogs.create` + `reports.view.self`; manager: `reports.view.team`; admin: `reports.view.all` + `employees.manage`; reviewer: `reports.view.all`), not by new codes | Adopted |
| A4 | `events.attendance.mark` also granted to MGR (self check-in); `worklogs.edit` granted to MGR (self), so a manager can correct their own logs | Adopted |
| A5 | Admin/HR is a time-logging role: ADM holds `worklogs.create`, `worklogs.edit` (self), `timesheets.submit` and `blockers.raise`, so their work is logged and reported like anyone else's | Adopted (confirmed) |
| A6 | Comp-off review of weekend/holiday work uses `leaves.approve` (team scope); an employee with no manager has no approver, and the API returns `LEAVE_NO_APPROVER` / `TIMESHEET_NO_APPROVER` | Adopted |
| A7 | **Roles are not seed data.** Administrators create, edit, clone and delete roles in a role editor (EMP-08, permission `roles.manage`, P1). The permission list stays in code because endpoints check it. Only one protected **System Administrator** role (all permissions, auto-updated with new permissions) exists at install so the first admin can sign in. Developer, Manager, Admin/HR and Reviewer are offered as templates in the editor, not stored until an admin saves them. A role change bumps the permission version of every holder | Adopted (changed on request) |
| A10 | **No business reference data is seeded; it is created from the frontend according to role access.** Categories (`categories.manage`), activity types (`activitytypes.manage`), offices (`offices.manage`), holidays (`holidays.manage`), leave types (`leavetypes.manage`), blocker types (`blockertypes.manage`), roles (`roles.manage`), teams (`teams.manage`) and settings overrides (`settings.manage`) are all managed in the UI, and any role can be given any of these permissions. Leave types and blocker types become data (CFG-05, CFG-06). **Stays in code**: anything the engine branches on (task statuses and transitions, blocker severity and status, timesheet states, `LeaveBehavior`, `ReportingBucket`, `CategoryPurpose`, permissions). A first-run checklist with reviewable **suggested sets** (CFG-07) makes the empty start practical. Seeded in every environment: only the permission catalog, the System Administrator role and the bootstrap admin | Adopted (changed on request) |
| A9 | Role editor guard rails: required permissions are auto-ticked (dependency map in code), a user cannot grant permissions they do not hold, delete is blocked while employees hold the role, and a change cannot leave zero active holders of `roles.manage` | Adopted |
| A8 | Role or manager changes bump a per-user permission version; stale tokens get `AUTH_TOKEN_STALE` and refresh | Adopted |

## B. Behavioural decisions

| # | Decision | Status |
|---|---|---|
| B1 | **Accounts are created by Admin/HR. Self sign-up exists but is off by default:** an administrator can enable it (CFG-08), and every request needs Admin/HR approval before sign-in (AUTH-07). The creator (within their office scope) enters the person's details and the system issues a temporary password, shown once. The person signs in on the login page with email and that password, is forced to choose their own password, and can change it any time. Works with no email provider. Replaces the earlier invite-link design and the reference document's open `POST /auth/register` | Adopted (confirmed) |
| B2 | A resource outside the caller's data scope returns **404**, not 403 (no existence leak). Missing permission returns 403 | Adopted |
| B3 | Concurrency uses ETag and `If-Match`: 428 if missing, 409 if stale, with the current version in the body | Adopted |
| B4 | **Hierarchy scope.** "Team" scope = everyone **below** the caller in the reporting tree (direct and indirect reports) plus members of teams the caller leads. Reporting lines are **effective-dated** (`EmployeeManagerAssignment`: employee, manager, from, to). A **current manager** sees all of a current report's data, past and present. A **former manager** sees only the data dated inside the period the person reported to them, and nothing from before or after. A person always sees their own data | Adopted (confirmed, replaces the earlier current-only rule) |
| B12 | **Offices and organization.** One organization contains many **offices** (CFG-04). Every employee belongs to one office. Roles are assigned with a **scope**: the whole organization, or one or more specific offices, so an HR user created under an office manages only that office's people, leave and holidays. The System Administrator is organization-wide | Adopted (confirmed) |
| B13 | **Local-first hosting.** The project runs on the developer machine (MySQL, Kestrel, Vite dev server); the source is on GitHub. Email goes through an `IEmailSender` abstraction: development writes messages to a local folder or a local SMTP catcher; the real provider is chosen later without code changes. SSO is not required now | Adopted (confirmed) |
| B14 | **The database is MySQL 8.0** (replaces SQL Server, 2026-12-24), accessed through `Microting.EntityFrameworkCore.MySql` (MIT licence). WorkLens uses its own `worklens` databases and a user limited to them. Row versions are set by the application and "unique among live rows" uses a generated column | Adopted (confirmed) |
| B5 | Project report scope: a project owner sees all members' effort; a non-owner manager sees only their team's rows and the report is marked partial | **Confirm** |
| B6 | Review is **optional**: a task of any type may go `IN_PROGRESS -> COMPLETED` directly (or via `IN_REVIEW`). `TODO -> COMPLETED` is still invalid. The BLOCKED status is set and cleared only by the blocker module. A blocked task can only be cancelled by a manager | Adopted (confirmed) |
| B7 | Project statuses: Planned, Active, On Hold, Completed, Archived. Logs are rejected on Completed and Archived projects and warned on On Hold. Archived projects remain reportable | Adopted |
| B8 | A log belongs to exactly one work date; work that crosses midnight (night incident) is entered as two logs | Adopted |
| B9 | Mandatory events auto-register every eligible employee and cancel overlapping optional registrations; the activity log is created only when attendance is confirmed (idempotent) | Adopted |
| B10 | Event-backed activity types carry an `EventBacked` flag: they cannot be logged by hand (`WORKLOG_ACTIVITY_REQUIRES_EVENT`), which prevents double-counting attendance | Adopted |
| B11 | Timesheet lock applies **only on manager approval** (`APPROVED`), not on `SUBMITTED` (Recall remains available while `SUBMITTED`). A `RETURNED` week, and a week after unlock, bypass the edit window for `timesheet.unlockWindowDays` (default 7). Only `APPROVED` weeks block leave approval and defer event auto-logs until reconciled. Note: confirm before Phase 4 whether editing logs during `SUBMITTED` auto-reopens to `OPEN` or flags the submission stale | Adopted (confirmed) |
| B12 | Event logs skip the overlap and duplicate rules but count toward the daily total | Adopted |
| B13 | No approval delegation when a manager is absent, no bulk timesheet approval, and managers cannot edit logs on an employee's behalf, all deferred to release 2 | Adopted |
| B14 | Utilization is computed from numerator and denominator sums (team ratio = sum of parts, never an average of percentages); denominators exclude approved leave and mandatory events | Adopted |
| B15 | The Mandatory, CountsAsWork and NonBillable flags are copied onto each work log at creation (snapshot), so later changes to an activity type do not rewrite history | Adopted |

## C. Data and platform decisions

| # | Decision | Status |
|---|---|---|
| C1 | **Entity IDs are GUIDv7** (`Guid.CreateVersion7()`), client or application generated. This replaces the "sequential GUID via the database" line in `01-system-architecture.md`; the audit design depends on IDs being known before save | Adopted |
| C2 | Every entity implements `IAuditable` or is on an explicit allow-list; `ExecuteUpdate`/`ExecuteDelete` are banned outside allow-listed jobs (they bypass the audit interceptor) | Adopted |
| C3 | **No seeded office.** CFG-04 moves to P1. The first office is a required setup step; creating it assigns it to every employee that has none. Until then time logging returns `SETUP_INCOMPLETE` (replaces the earlier "Default office" decision) | Adopted (changed on request) |
| C4 | Employees carry effective-dated `officeId`, `contractedMinutesPerDay`, plus `joinDate` and `lastWorkingDate` | Adopted |
| C5 | Settings added to CFG-03: `workday.start`, `workday.end`, `worklog.minuteIncrement`, `worklog.autoStartTask`, `worklog.overrunPercent`, `timesheet.toleranceMinutes`, `timesheet.unlockWindowDays`, `timesheet.correctionWindowDays`, `leave.backdateDays`, `leave.balanceEnforced`, leave entitlements, `compoff.*`, `reminders.dailyLocalTime`, `tasks.selfAssign.enabled`, `reports.utilization.strategy`. `hoursPerDay` and `weekStart` are effective-dated. Account-lockout thresholds stay in configuration files, not editable settings | Adopted |
| C6 | Activity types gain a required `ReportingBucket` enum (Learning, CompanyActivity, Meeting, Other) used by the utilization split | Adopted |
| C7 | (Superseded by A10: nothing is seeded.) The suggested sets in code offer the categories and activity names used in the scenario list but missing from the module lists: KNOWLEDGE_SHARING, EVENT_ORGANIZATION, BLOCKED_WAITING, KNOWLEDGE_TRANSFER and a general "Self-learning" activity | Adopted |
| C8 | Account lockout (per account, AUTH-05) and rate limits (per endpoint, PLT-10) are separate mechanisms; the AUTH spec does not repeat the rate-limit numbers | Adopted |
| C9 | The notification type catalog in `notifications.md` is the list of triggers every feature must call; some types are locked (users cannot disable them) | Adopted |
| C10 | **Naming:** the entity is `ProjectTask` and its status enum `ProjectTaskStatus`, because `Task` and `TaskStatus` collide with `System.Threading.Tasks` types. The table, API path and UI keep the plain word "task". Full glossary in `08-naming-conventions.md` | Adopted |
| C11 | **Clean Code deviations, on purpose:** (a) `Result<T>` for expected business failures and exceptions only for the unexpected, instead of exceptions everywhere; (b) the `I` prefix on C# interfaces and `_camelCase` private fields, following .NET convention (book rule G24 "follow standard conventions" outranks its Java-era advice). Both explained in `08` and `09` | Adopted |
| C12 | **Function size:** target under 20 lines, hard limit 30, at most 3 parameters, no boolean flag arguments (stricter than the first draft of the standards) | Adopted |

## D. Cross-module contracts to implement exactly once

1. `ITaskTransitionService.ApplySystemTransition` (used by the blocker module; stores `statusBeforeBlock`; emits `TaskCompleted`).
2. `PRJ_NOT_ACCEPTING_WORK` (shared by tasks and logs) and `PRJ_OPEN_TASKS_EXIST`.
3. One working-day ageing rule shared by BLK-03 escalation, RPT-04 and the dashboards.
4. One reminder service shared by LOG-07 and the manager dashboard's reminder endpoint, with a dedup of one reminder per employee per day.
5. Timesheet status (`timesheetStatus`) exposed to RPT-01 and the missing-log widget.
6. Notification endpoints (`/notifications/unread-count`, `/notifications`, `/notifications/read-all`) are owned by NTF-01 and consumed by the app shell.
7. The expected-hours calculator (LVE-05) is the only place that computes expected hours.

## E. Open questions for the product owner

These change scope or policy, so they are the user's to decide. Defaults above apply until answered.

1. **Review is mandatory before completion?** (B6) If tasks may go straight from In Progress to Completed, the transition table and about 15 scenarios change.
2. **Is Admin/HR a time-logging role?** (A5) If not, remove their log and timesheet permissions.
3. (Decided, B1: accounts are created by Admin/HR; self sign-up is off by default and needs approval.)
4. (Decided, B11: timesheet locks only on manager approval `APPROVED`, not on `SUBMITTED`.)
5. **Project report visibility for non-owner managers?** (B5)
7. **Hosting, email provider, SSO, number of offices, retention and HR policy on review packs** (see `06-delivery-roadmap-and-risks.md`, open decisions).
