# WorkLens

Developer work tracking and progress reporting: projects and tasks, daily work logs, time tracking, leave and company events, blockers, timesheets, and role-based reports. Built with .NET 10 and React 19.

**Status:** first release, a working subset of the planned features (accounts and roles, projects, tasks, work logs, timesheets, leave, events, blockers, reports). Planning is in `docs/`; the feature tracker is `WorkLens-Feature-Tracker.xlsx`.

## Start here

| I want to | Read |
|---|---|
| Understand the system | `docs/01-system-architecture.md` |
| Follow the rules before writing any feature | `docs/10-engineering-rules.md` |
| See what to build and in what order | `docs/06-delivery-roadmap-and-risks.md`, `WorkLens-Feature-Tracker.xlsx` |
| Read a feature spec and its test scenarios | `docs/features/` |

## First-time setup

Requirements: .NET SDK 10.0.301 or later, Node 22 or later (24 recommended), Git, MySQL Server 8.0.

```powershell
node scripts/setup.mjs            # installs the git hooks (commit and push checks)
npm --prefix frontend install     # frontend dependencies
dotnet restore backend/WorkLens.sln
```

## Local database

1. As a MySQL administrator (for example in MySQL Workbench), create the databases and a user that can reach only them:

   ```sql
   CREATE DATABASE worklens CHARACTER SET utf8mb4;
   CREATE DATABASE worklens_test CHARACTER SET utf8mb4;
   CREATE USER 'worklens'@'localhost' IDENTIFIED BY '<your password>';
   GRANT ALL PRIVILEGES ON worklens.* TO 'worklens'@'localhost';
   GRANT ALL PRIVILEGES ON worklens_test.* TO 'worklens'@'localhost';
   ```

2. Copy `backend/.env.example` to `backend/.env` and fill it in. The file is ignored by git.
3. Run the API. In Development it applies migrations and seeds the permissions, the System Administrator role and the first admin:

   ```powershell
   dotnet run --project backend/src/WorkLens.Api
   ```

4. View the data in HeidiSQL or MySQL Workbench: host `localhost`, port `3306`, database `worklens`.

`.env` is read only when `ASPNETCORE_ENVIRONMENT` is `Development`, which the launch profiles set. Integration tests **drop and recreate** `worklens_test` (or the database named by `ConnectionStrings__WorkLensTestDatabase`, which must end in `_test`).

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
