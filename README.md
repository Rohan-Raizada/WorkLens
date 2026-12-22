# WorkLens

Developer work tracking and progress reporting: projects and tasks, daily work logs, time tracking, leave and company events, blockers, timesheets, and role-based reports. Built with .NET 10 and React 19.

**Status:** Phase 0 (foundations). Planning is in `docs/`; the feature tracker is `WorkLens-Feature-Tracker.xlsx`.

## Start here

| I want to | Read |
|---|---|
| Understand the system | `docs/01-system-architecture.md` |
| Follow the rules before writing any feature | `docs/10-engineering-rules.md` |
| See what to build and in what order | `docs/06-delivery-roadmap-and-risks.md`, `WorkLens-Feature-Tracker.xlsx` |
| Read a feature spec and its test scenarios | `docs/features/` |

## First-time setup

Requirements: .NET SDK 10.0.301 or later, Node 22 or later (24 recommended), Git, SQL Server LocalDB (from Phase 0.4).

```powershell
node scripts/setup.mjs            # installs the git hooks (commit and push checks)
npm --prefix frontend install     # frontend dependencies
dotnet restore backend/WorkLens.sln
```

## Everyday commands

| Command | What it does |
|---|---|
| `npm run verify` | Fast checks on everything (what pre-commit runs on staged files) |
| `npm run verify:full` | Full checks, identical to pre-push and CI |
| `npm run check:scenarios` | Scenario traceability summary |
| `npm run check:scenarios -- --feature TSK-05` | Is every scenario of one feature implemented? |
| `dotnet test backend/WorkLens.sln` | Backend tests |
| `npm --prefix frontend test` | Frontend tests |
| `npm --prefix frontend run dev` | Frontend dev server |
| `dotnet run --project backend/src/WorkLens.Api` | API |

## Layout

```
backend/    .NET solution: src/ (Shared, Domain, Application, Infrastructure, Api) and tests/
frontend/   React + TypeScript (Vite, Vitest, ESLint, Prettier)
docs/       planning, specs, standards
tools/      check-scenarios (traceability)
scripts/    setup, verify, commit-message check
.githooks/  pre-commit, commit-msg, pre-push
```

## Note on the folder path

The current checkout lives in a folder whose name contains `&`. Frontend npm scripts call Node directly so they work anyway, but tools that go through `cmd.exe` can break on that character. Moving the repository to a path without `&` (for example `C:\dev\WorkLens`) is recommended.
