# 06. Delivery Roadmap

Build order is driven by three rules: (1) foundations before features, (2) each phase ends in something a real user can use and a stakeholder can demo, (3) the riskiest, most cross-cutting logic (permissions, expected hours, work log rules) is built early and tested hardest.

Estimates assume a small team (1 to 2 backend, 1 to 2 frontend, part-time QA/design) and 2-week sprints. One engineer working alone should roughly double the calendar time. Treat the numbers as planning ranges, to be re-estimated after Phase 0.

## Phase 0: Foundations (Sprints 1-2)

**Outcome:** an empty but production-shaped system: build, lint, test, deploy and sign-in all work end to end.

| # | Work item | Features |
|---|---|---|
| 0.1 | Repo scaffold: `backend/`, `frontend/`, `docs/`, `tools/`, `.editorconfig`, `.gitattributes`, `Directory.Build.props` (analyzers, warnings as errors), `global.json` | PLT-13 |
| 0.2 | CI pipeline with all gates from `05-testing-strategy-and-quality-gates.md` (even with only sample tests) | PLT-13 |
| 0.3 | Backend skeleton: layers, `Shared` (Result, Error, PagedResult), constants classes, enums, `IClock`, DI per module | PLT-02, 03, 04 |
| 0.4 | EF Core, base entities, soft delete, audit interceptor, rowversion, first migration, minimal idempotent seed runner (permissions, System Administrator, bootstrap admin) | PLT-06, 14, ADT-02 |
| 0.5 | Generic building blocks: repository, specifications, paging, rule runner, CRUD base, ProblemDetails mapper | PLT-05 |
| 0.6 | Auth core: users, roles, permissions tables, JWT + refresh rotation, `[HasPermission]`, policy provider, permission cache | AUTH-01, 02, PLT-01 |
| 0.7 | Frontend skeleton: Vite, TypeScript strict, ESLint/Prettier/Husky, theme, router, query client, API client generation, i18n, error boundary | AUTH-06 |
| 0.8 | Shared component library v1 + Storybook (layout, DataTable, forms, dialogs, feedback, PermissionGate) | all |
| 0.9 | Architecture tests and the scenario-traceability tool | PLT-13 |
| 0.10 | Observability: Serilog, correlation ID, health checks, OpenTelemetry | PLT-04, 11 |

**Exit criteria:** log in as a seeded Admin, see a permission-aware shell, `GET /health/ready` green, CI green on `main`, deploy to Dev works, one sample feature slice proves the full pattern (API + tests + screen + tests).

## Phase 1: People, projects, configuration (Sprints 3-4)

AUTH-03, 04, 05 (reset, change, lockout), EMP-01 to 06 and EMP-08 (role editor), CFG-01 to 07 (categories, activity types, settings, offices, leave types, blocker types, first-run setup), PRJ-01 to 04, NTF-02 (outbox + email for invites and resets), PLT-10 (rate limits).

**Exit:** Admin or HR creates user accounts with temporary passwords, assigns roles and managers, creates categories and settings; Manager creates a project and adds members.

## Phase 2: Tasks and work logs, the core (Sprints 5-8)

TSK-01, 03 to 05, 07, 08; LOG-01, 02, 03, 07; LVE-01 and LVE-05 (holidays and the expected-hours calculator are needed by logs); the whole work-log rule chain; DSH-01.

**Exit:** a developer can plan their tasks and log a full week with every rule enforced; the numbers on the dashboard match the logs. *This is the first usable release (MVP-alpha) for a pilot team.*

## Phase 3: Blockers, leave, events (Sprints 9-11)

BLK-01 to 04 (+ escalation job), LVE-02, 03, EVT-01 to 06, NTF-01, DSH-02, LOG-05 (templates), PRJ-05.

**Exit:** blockers visible and escalating; leave approved and reflected in expected hours; events create activity logs automatically.

## Phase 4: Timesheets and reports (Sprints 12-14)

TMS-01 to 03, RPT-01 to 03, RPT-07 (CSV), LOG-04, LOG-08, ADT-01, DSH-04.

**Exit:** weekly submit and approve cycle works; weekly, project and utilization reports reconcile to the penny of minutes with seeded data. *MVP release to all teams.*

## Phase 5: Hardening and pilot (Sprints 15-16)

Performance tuning against the load dataset, security review and penetration pass, accessibility audit, UAT with real users, data migration or import (EMP-07 if needed), runbooks, backup and restore drill, monitoring dashboards and alerts, go-live checklist.

**Exit:** all gates green, no open high severity bugs, UAT sign-off, rollback rehearsed.

## Phase 6: Release 2 and beyond (after go-live)

TSK-02 (board), TSK-06, 09, LOG-06 (timer), BLK-05, LVE-04, 06, EVT-07, TMS-04, RPT-04 to 06 and PDF, DSH-03, NTF-03, CFG-04, EMP-07, PLT-09, 15, 18.

## Phase timeline at a glance

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    axisFormat  %b %Y
    section Foundations
    P0 Foundations           :p0, 2027-01-04, 28d
    section Build
    P1 People and projects   :p1, after p0, 28d
    P2 Tasks and logs        :p2, after p1, 56d
    P3 Blockers leave events :p3, after p2, 42d
    P4 Timesheets reports    :p4, after p3, 42d
    section Release
    P5 Hardening and pilot   :p5, after p4, 28d
```

## First 10 working days (concrete)

| Day | Output |
|---|---|
| 1 | Repo scaffold committed; branch protection and PR template; `docs/` merged |
| 2 | `dotnet new` solution with the five projects, `Directory.Build.props`, `.editorconfig`, analyzers on, empty tests project building |
| 3 | CI pipeline running build + format + analyzers on a PR |
| 4 | Vite app, strict TS, ESLint + Prettier + Husky; CI frontend job |
| 5 | `Shared` types, constants classes, `IClock`, first enums; unit tests for `Result` and paging |
| 6 | `DbContext`, base entities, soft-delete filter, audit interceptor, first migration; data tests on SQL Server |
| 7 | Roles, permissions, seed; `HasPermission` attribute and policy provider with tests |
| 8 | Login and refresh endpoints with tests; ProblemDetails mapper |
| 9 | Frontend API client generation, login page using shared form components, route guard |
| 10 | Vertical slice demo: Admin signs in, sees permission-based menu; all gates green |

## Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Expected-hours logic is subtly wrong (leave, holidays, mid-week joiners, time zones) | Wrong timesheets and reports, loss of trust | Build `LVE-05` first as a pure, heavily tested calculator; property-based tests; one shared service used by everything |
| Scope creep (events, comp-off, approvals multiply) | Late delivery | Priorities in the catalog are binding; P2/P3 need an explicit trade-off |
| Reports slow at scale | Poor adoption | Indexes designed from the queries, load test early (Phase 2), read models if needed |
| Developers dislike logging time | Low data quality | Fast entry (weekly grid, copy, templates, timer), reminders, no punitive framing, pilot team feedback each sprint |
| Privacy and misuse of data in reviews | Trust and legal risk | Permission scoping, audit of who viewed review packs, clear policy agreed with HR before go-live |
| Over-engineering from generic abstractions | Slow progress | Generic only where behaviour is identical (CRUD, paging, rules runner); review gate on new abstractions |
| Key-person dependency | Bus factor | Docs-first, ADRs, pairing, standards enforced by tooling |
| Migration mistakes in production | Outage or data loss | Reviewed migrations, tested on a copy of production-like data, backup before apply, rollback plan |
| Test suite becomes slow | Developers bypass it | Pyramid discipline, parallel runs, fast unit layer under 2 minutes |

## Open decisions to settle in Phase 0

1. Database: SQL Server assumed (tooling is present). Confirm.
2. Hosting: **local machine for now**, source on GitHub (decision B13). The email provider is chosen later; `IEmailSender` hides it.
3. SSO: local accounts in the MVP; is company SSO (Entra ID / OIDC) wanted later? The auth module is designed so an external identity provider can be added without changing the permission model.
4. Who owns the holiday calendar and event calendar, and is there answered: yes, offices are first-class (decision B12).
5. HR policy for how review packs may be used, and retention periods for logs.
6. (Decided, B4: full reporting tree with effective-dated history.)
7. The utilization definition the business wants (the default is configurable).
