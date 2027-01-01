# WorkLens: session context (handoff)

Last updated 2026-12-22. Paste or point a new session at this file, then at `docs/10-engineering-rules.md`.

## Project
**WorkLens**: internal developer work-tracking app (projects and tasks, work logs, time, leave, company events, blockers, timesheets, role-based reports). Owner: Rohan. Repo: `C:\Users\rohan.raizada\OneDrive - InTimeTec Visionsoft Pvt. Ltd.,\Desktop\L&C Project\WorkLens`, GitHub `https://github.com/Rohan-Raizada/WorkLens.git`, branch `main`. **Nothing is committed yet** (only the initial commit exists). Hosting is the local machine for now; email provider is chosen later.

## Stack
.NET 10 (SDK 10.0.301), ASP.NET Core controllers, EF Core, MySQL 8.0 (decision B14), xUnit + NSubstitute + Shouldly, NetArchTest. React 19 + TypeScript 6.0 (strict), Vite, TanStack Query, React Hook Form + Zod, MUI, Vitest, Testing Library, ESLint 9, Prettier. Node 24. Modular monolith, Clean Architecture (Shared, Domain, Application, Infrastructure, Api).

## Decisions made (full list: `docs/07-decisions-and-open-questions.md`)
- Permission-based RBAC, deny by default. Starter roles (Developer, Manager, Admin/HR and Reviewer) are seeded once and editable; admins add more in the role editor (EMP-08). Also seeded: permission catalog, protected System Administrator role, bootstrap admin.
- No business reference data seeded: categories, activity types, offices, holidays, leave types, blocker types are created in the UI (CFG-01..07), with reviewable "suggested sets" and a first-run setup checklist (CFG-07). Logging is blocked (`SETUP_INCOMPLETE`) until one office and one category exist.
- Offices replace "locations". Roles are assigned with a scope: organization-wide or specific offices (HR per office).
- Accounts are created by Admin/HR with a temporary password shown once; user signs in on /login and must change it. No invite links, works without email. Self sign-up is off by default; when enabled in Application settings (CFG-08) each request needs Admin/HR approval (B1, AUTH-07).
- Manager scope = whole reporting tree below them, with effective-dated reporting lines. Current manager sees all history; former manager sees only the window they managed (B4).
- Task review is optional: IN_PROGRESS -> COMPLETED allowed for any task type (B6). Admin/HR log time like everyone (A5).
- Naming: entity `ProjectTask` / enum `ProjectTaskStatus` (avoids .NET `Task` clash). Clean Code rules in docs 08 and 09.
- **Decided B11:** Timesheet locks **only on manager approval** (`APPROVED`), not on `SUBMITTED` (Recall remains available while `SUBMITTED`). Still open: retention and HR policy for review packs, SSO later, utilization definition, and log-edit behavior during `SUBMITTED` (reopen vs stale flag) before Phase 4.

## What exists
- `docs/` 01 architecture, 02 standards, 03 feature catalog and permission matrix, 05 testing strategy, 06 roadmap, 07 decisions, 08 naming, 09 clean code, **10 engineering rules**; `docs/features/` 15 specs with **1,480 scenarios** (AUTH 133, EMP 156, PRJ 80, TSK 154, LOG 111, EVT 102, LVE 90, BLK 75, TMS 65, CFG 129, RPT 103, DSH 48, NTF 48, ADT 36, PLT 150).
- `WorkLens-Feature-Tracker.xlsx`: 101 features, 1,480 scenarios, permissions, phases, checklists, decisions, dashboard. Generated from docs by a script (scratchpad `build_tracker.py`, not in repo); regenerating wipes typed statuses.
- Phase 0 scaffold (done, uncommitted): `backend/WorkLens.sln` (5 src projects + 5 test projects, central package management, analyzers as errors, `nuget.config` nuget.org only), `Result`/`Error` with tests, `/health/live`, architecture tests; `frontend/` (Vite, strict TS, ESLint with project rules, Vitest, 3 tests); `tools/check-scenarios` (traceability, `done-features.json` empty); `scripts/verify.mjs`, `scripts/setup.mjs`, `scripts/check-commit-msg.mjs`; `.githooks/` (pre-commit, commit-msg, pre-push); `.github/workflows/ci.yml` and PR template; `CLAUDE.md`.
- Last full `verify` run: all steps passed except frontend tests, which timed out starting workers under load; fixed with `pool: 'threads'`, tests pass alone. Full run not repeated since.

## Workflow rules (summary of docs/10)
Spec first, tests first: write every scenario as a PENDING test (`[Fact(Skip = "PENDING")]` + `[Trait("Scenario","XXX-S01")]`, or `it.todo('XXX-S01: ...')`), commit, then un-pend and implement one scenario at a time. Hooks run `scripts/verify.mjs`. Never `--no-verify`, never weaken scenario tests, do not commit or push unless asked. Conventional Commits. Branches `feature/<ID>-name`. A feature is Done only with zero pending/missing scenarios, then add it to `tools/check-scenarios/done-features.json`.

## Gotchas
- Repo path contains `&` and sits in OneDrive: npm shims break (scripts call node directly), and everything is slow (full verify about 10 min, lint 3 min). Recommend moving to e.g. `C:\dev\WorkLens`.
- Python on Windows writes CRLF by default; use LF (dotnet format checks line endings). Real Python: `~/AppData/Local/Programs/Python/Python315/python.exe`.
- `sonarjs` and `unicorn` ESLint plugins conflicted with ESLint 9 peers; not installed yet.
- Company NuGet feeds on this machine require the repo `nuget.config`.
- Installing packages needs the user's approval in this environment.

## Next steps
1. User decision: commit the setup on `chore/project-initialization` (not done); set up GitHub branch protection.
2. Re-run `npm run verify:full` once to confirm all green; consider moving the repo off OneDrive.
3. Resolve B11 (timesheet lock) before TMS work.
4. Continue Phase 0 per `docs/06-delivery-roadmap-and-risks.md` items 0.3 to 0.10: Shared constants/`IClock`/`PagedResult`, EF Core + base entities + audit interceptor + first migration + seed runner, generic repository/specification/rule-runner, JWT auth core with `[HasPermission]` (AUTH-01, AUTH-02, PLT-01), frontend skeleton (router, query client, API client generation, i18n), shared component library + Storybook, Serilog/health checks/OpenTelemetry (PLT-11 has 2 pending example tests).
5. Then Phase 1 (AUTH-03..05, EMP, CFG-01..07, PRJ-01..04; AUTH-07 and CFG-08 are P2 and come later). Update tracker statuses in each PR.
