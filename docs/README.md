# WorkLens: Planning Documents

WorkLens gives a clear view of where everyone's time goes: projects, tasks, daily work logs, company events, leave, blockers, timesheets and reports, with role-based access.

## Reading order

| Doc | What it answers |
|---|---|
| [01-system-architecture.md](01-system-architecture.md) | How the system is structured, key decisions, security, data, delivery |
| [02-coding-standards-and-tooling.md](02-coding-standards-and-tooling.md) | Code rules: no magic values, generic building blocks, shared components, linting, Git, Definition of Done |
| [03-feature-catalog-and-permission-matrix.md](03-feature-catalog-and-permission-matrix.md) | Every feature with ID, roles, priority; the permission (RBAC) matrix; screen inventory |
| [features/](features/) (step 04) | Per-module specs: wireframe, flow, rules, API, and the scenario table that the tests must cover (list below) |
| [05-testing-strategy-and-quality-gates.md](05-testing-strategy-and-quality-gates.md) | Test pyramid, scenario traceability, quality gates, E2E journeys, CI/CD |
| [06-delivery-roadmap-and-risks.md](06-delivery-roadmap-and-risks.md) | Phases, first 10 days, risks, open decisions |
| [07-decisions-and-open-questions.md](07-decisions-and-open-questions.md) | How gaps between the specs and the catalog were resolved; questions for the product owner. **Wins over the catalog where they differ** |
| [08-naming-conventions.md](08-naming-conventions.md) | How every file, class, method, table, endpoint and screen is named; the glossary of business terms |
| [09-clean-code-guidelines.md](09-clean-code-guidelines.md) | The *Clean Code* book applied to this project, with the review checklist and non-negotiable rules |

(Step `04` is the `features/` folder: the numbering follows the order in which you would read them.)

## Feature specs (`features/`): 15 files, 1,480 test scenarios

| File | Covers | Scenarios | ID prefix |
|---|---|---|---|
| [authentication-and-session.md](features/authentication-and-session.md) | Sign-in, tokens, password reset, app shell, error pages, self sign-up | 133 | `AUTH` |
| [employees-and-teams.md](features/employees-and-teams.md) | Employee directory, account creation with temporary passwords, role assignment, role editor, teams, profile | 156 | `EMP` |
| [projects.md](features/projects.md) | Projects, members, status lifecycle, overview | 80 | `PRJ` |
| [tasks.md](features/tasks.md) | Tasks, board, transitions, sub-tasks, comments | 154 | `TSK` |
| [work-logs.md](features/work-logs.md) | Daily logs, weekly grid, templates, timer, reminders | 111 | `LOG` |
| [company-events.md](features/company-events.md) | Events, registration, attendance, automatic logs | 102 | `EVT` |
| [leave-and-holidays.md](features/leave-and-holidays.md) | Leave, holidays, expected-hours calculator | 90 | `LVE` |
| [blockers.md](features/blockers.md) | Raising, escalating and resolving blockers | 75 | `BLK` |
| [timesheets.md](features/timesheets.md) | Weekly submit, approve, return, lock | 65 | `TMS` |
| [configuration-and-settings.md](features/configuration-and-settings.md) | Categories, activity types, settings, offices, leave types, blocker types, first-run setup, feature switches | 129 | `CFG` |
| [reports.md](features/reports.md) | Weekly, project, utilization, blocker, review-pack, event reports and export | 103 | `RPT` |
| [dashboards.md](features/dashboards.md) | Developer, manager, admin and reviewer dashboards | 48 | `DSH` |
| [notifications.md](features/notifications.md) | In-app and email notifications | 48 | `NTF` |
| [audit-log.md](features/audit-log.md) | Audit capture and viewer | 36 | `ADT` |
| [platform-capabilities.md](features/platform-capabilities.md) | Permissions engine, errors, logging, paging, jobs, security | 150 | `PLT` |

## Tech stack (decided)

- **Backend:** .NET 10 (LTS), ASP.NET Core controllers, EF Core, MySQL 8.0, FluentValidation, Serilog, xUnit
- **Frontend:** React 19, TypeScript (strict), Vite, TanStack Query, React Hook Form + Zod, MUI, Vitest, React Testing Library, Playwright, Storybook
- **Quality:** Roslyn analyzers + `.editorconfig`, ESLint 9 + Prettier, architecture tests, mutation tests, CI gates

## Assumptions to confirm

1. MySQL 8.0 is the database (decision B14; Docker is not installed on the development machine).
2. Local accounts in the first release; SSO later.
3. A single company, so no multi-tenancy.
4. Modular monolith, one deployable API and one SPA.
5. Small team, 2-week sprints.

## Conventions used in these docs

- Feature IDs: `<MODULE>-<nn>` (for example `LOG-03`). Scenario IDs: `<MODULE>-S<nn>`.
- Priorities: P1 MVP, P2 release 2, P3 later.
- Permission codes are lower-case dotted (`tasks.manage`); error codes are UPPER_SNAKE_CASE.
