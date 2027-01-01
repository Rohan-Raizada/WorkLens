# 10. Engineering rules (read before every feature)

This is the rule file. It is short on purpose. If a rule here conflicts with another doc, this file wins on **process**; docs 02, 05, 08 and 09 win on code style, testing detail and naming. Humans and AI assistants follow the same rules.

## 1. Golden rules

1. **Spec first.** No feature is started without its spec in `docs/features/` and its row in the tracker. If the spec is wrong, fix the spec in the same PR, never the code alone.
2. **Tests first.** Every scenario of a feature becomes a test **before** the feature code exists (section 3).
3. **Nothing unchecked reaches the remote.** `pre-commit` and `pre-push` run the checks in section 4. CI runs them again. `--no-verify` is never used; if a hook is wrong, fix the hook in its own PR.
4. **`main` and `dev` are always green.** `dev` is the integration branch with the latest verified code; `main` holds releasable code promoted from `dev` via PR. Work happens on short-lived branches created from `dev`, merged into `dev` by reviewed PR.
5. **One feature (or one slice of it) per branch and per PR.** About 400 changed lines at most, excluding generated files.
6. **No magic values.** Constants, enums and message keys only (doc 02, rule zero).
7. **Never weaken a test to make it pass.** A failing test means the code or the spec is wrong. Deleting, skipping or loosening a scenario test needs the spec changed first.
8. **Secrets never enter git.** Local secrets live in user-secrets or `.env.local` files that are ignored.

## 2. Feature workflow (the loop)

| Step | What you do | Exit check |
|---|---|---|
| 1 Ready | Spec, wireframe, permissions, API contract and scenarios exist; open decisions for this feature are resolved | Tracker row has an owner |
| 2 Branch | `git switch -c feature/<ID>-short-name` from an up-to-date `dev` | Name matches the rule in section 5 |
| 3 Plan the tests | Read the scenario table; decide the layer of each test (unit, integration, component, E2E) | Every scenario ID has a planned test |
| 4 Red | Write **all** scenario tests as compilable, **pending** tests (section 3) and commit them: `test(TSK-05): add pending scenarios` | Hooks green, traceability shows every ID as PENDING |
| 5 Green, one scenario at a time | Un-pend one test (or a small group), see it fail for the right reason, write the least code to pass, run the unit suite | Test passes; no other test broke |
| 6 Refactor | Clean up with tests green: naming, function size, duplication, shared components | Doc 09 checklist |
| 7 Commit | Small commits, Conventional Commit messages, each one green | Hooks pass |
| 8 Verify | `npm run verify:full` from the repo root (same as pre-push and CI) | All green, no pending left for this feature |
| 9 PR | Fill the template: scenario IDs covered, screenshots, migration notes, permission impact | CI green, one review |
| 10 Done | Definition of Done in doc 02 section 7; mark the feature and its scenarios in the tracker | Tracker updated in the PR |

## 3. Test-first rules

1. **Scenario IDs are the contract.** Each scenario in the spec gets at least one test carrying its ID (used by `tools/check-scenarios`), paired with a short plain-English description so developers never have to look up a bare ID:
   - C#: `[Trait("Scenario", "TSK-S73")]` on the test method **plus** an XML `<summary>` explaining the scenario in plain English.
   - TypeScript: the ID starts the test title, `it('TSK-S73: completes a task directly from IN_PROGRESS', ...)`.
2. **Pending tests** are how red is committed without breaking the build. A pending test is compilable, has the ID, and is explicitly skipped with the marker `PENDING`:
   - C#: `[Fact(Skip = "PENDING")]`
   - TypeScript: `it.skip('TSK-S73: ... PENDING', ...)` or `it.todo('TSK-S73: ...')`
   Any other skip is a hook failure. Pending is allowed on a feature branch and in `dev`/`main` only for features not yet declared done.
3. **A feature is done** only when `tools/check-scenarios` reports zero PENDING and zero MISSING for it (the feature is then added, with its ID and name, to `fullyTestedFeatures` in `tools/check-scenarios/done-features.json`, and CI enforces it forever after).
4. **Layer by scenario.** Use the layer in the spec table. Pure rules and calculators are unit tests with no IO. Anything about SQL, filters, concurrency or permissions through the pipeline is an integration test. Screens are component tests. Only the named journeys are E2E.
5. **Test quality:** one behaviour per test, Arrange/Act/Assert, no logic in tests, `Method_Condition_ExpectedResult` names, builders for data, `FakeClock` for time, no real network, no sleeping. A test must fail when the behaviour is removed (check once by breaking the code).
6. **Boundaries are scenarios too:** 0, 1, max, max+1, empty, null, unicode, DST, year end, leap day. If the spec lacks one you think of, add the scenario row to the spec in the same PR.
7. **Coverage is a floor, not the goal.** Gates in doc 05 section 3. Never write assertion-free tests to move the number.

## 4. Checks enforced by hooks and CI

| Check | pre-commit (seconds) | pre-push (minutes) | CI |
|---|---|---|---|
| Block secrets and forbidden files (`.env`, keys, `*.pfx`, credentials) | yes | yes | yes |
| Commit message is Conventional Commits and names a feature ID or `chore` | yes (commit-msg) | - | yes (PR title) |
| Formatting (`dotnet format`, Prettier) on staged files | yes | whole repo | whole repo |
| Lint (ESLint, `--max-warnings 0`) | staged files | whole repo | whole repo |
| Typecheck (`tsc --noEmit`) | yes | yes | yes |
| Build with warnings as errors (analyzers) | yes | Release | Release |
| Unit tests | yes | all | all |
| Integration, component tests | - | yes | yes |
| Scenario traceability, spec mode (no unknown or duplicate IDs, pending marker valid) | yes | yes | yes |
| Scenario traceability, strict mode for done features | - | yes | yes |
| Architecture tests | yes (in unit run) | yes | yes |
| No focused or stray tests (`.only`, `fit`, `Skip` without `PENDING`) | yes | yes | yes |
| Dependency audit (`dotnet list package --vulnerable`, `npm audit --audit-level=high`) | - | yes | yes |
| Not pushing directly to `main` or `dev` | - | yes | branch protection |

Install the hooks once per clone: `node scripts/setup.mjs`. The hooks run `scripts/verify.mjs`; run it by hand any time: `npm run verify` (fast), `npm run verify:full` (everything).

## 5. Git, branches, commits, PRs

- **Branch model:**
  - `main`: releasable branch; updated only by reviewed PR from `dev` (or urgent hotfix PR).
  - `dev`: integration branch with the latest verified code.
  - Working branches (`feature/short-name`, `fix/short-name`, `chore/short-name`, `docs/short-name`) branch from the latest `dev` and open PRs back into `dev`. Use plain-English names (e.g., `feature/database-foundation`, `feature/login-and-permissions`) and list tracker IDs in the PR description.
- **Commits:** `type(scope): subject` with type in `feat|fix|test|refactor|docs|chore|build|ci|perf`, scope = module name, subject in the imperative, under 72 characters. Example: `feat(tasks): enforce task status transition rules`. Tests-first commits use `test(...)`.
- **Commit hygiene:** each commit builds and passes the unit tests; no "wip" commits on shared branches; never commit generated files, build output or logs.
- **PRs:** template is mandatory; link the tracker row and scenario IDs; target `dev` (or `main` when promoting a release from `dev`); squash merge feature PRs with the PR title as the Conventional Commit (use a regular merge commit when promoting `dev` -> `main` so history stays aligned); delete feature branches after merge.
- **`main` and `dev` protection** (set on GitHub): PR required, 1 review, required status checks, up to date, no force-push, no direct push.

## 6. Code rules in one screen

- Layers: Domain has no dependencies; Application depends on Domain; Infrastructure and Api depend on Application; verified by architecture tests.
- Expected failures return `Result<T>` with a stable error code; exceptions are for the unexpected. Controllers are thin and carry `[HasPermission]`.
- Functions under 20 lines (hard limit 30), at most 3 parameters, no boolean flag arguments, one level of abstraction.
- Names say what they are (doc 08). No `Manager`, `Helper`, `Util`, `Data`, `Info`; no abbreviations; no comments that restate code.
- Frontend: feature folders, shared components first (check `shared/` before writing UI), server state in TanStack Query, forms with React Hook Form and Zod, permission checks only through `can('code')`.
- Every write is audited; every list is paged; every PUT uses `If-Match`; dates are UTC instants plus `DateOnly` work dates; IDs are GUIDv7.
- Logs never contain passwords, tokens, or personal data beyond ids.

## 7. Best practices adopted for this project

1. **Short-lived branches off `dev`.** Merge into `dev` at least daily when possible; promote `dev` to `main` in clean reviewed PRs.
2. **Vertical slices.** Deliver a feature end to end (API, UI, tests) rather than all APIs then all screens.
3. **Walking skeleton first.** Phase 0 proves login, a guarded endpoint, a guarded screen, CI and one test of each layer before any feature work.
4. **Decisions as ADRs.** Any choice that is expensive to reverse gets a short file in `docs/adr/` (context, decision, consequences).
5. **Contract first.** Write the OpenAPI shape in the spec; generate the TypeScript client; never hand-write API types.
6. **Migrations are reviewed code:** expand/contract, never edit a merged migration, one concern per migration.
7. **Feature flags** only for work that cannot be finished in one PR; remove them within two releases.
8. **Fail loudly in development:** analyzers as errors, strict TypeScript, no `any`, no unhandled promise rejections.
9. **Keep the tracker honest:** update the workbook status in the same PR as the code; a feature with PENDING scenarios is never "Done".
10. **Boy Scout Rule:** leave the file cleaner than you found it, in a separate `refactor` commit.
11. **Time-box spikes** (one day) in a `spike/` branch that is never merged; the result is an ADR or a spec update.
12. **Dependencies:** add few, pin versions through central package management and a lockfile, review the licence, run the audit before adding.

## 8. Rules for AI assistants working in this repo

1. Read this file, the feature spec and the scenario table before writing code. State which feature ID and which scenarios the change covers.
2. Write the pending tests first, then un-pend and implement one scenario at a time. Show red before green by running the test.
3. Never use `--no-verify`, never skip or delete a scenario test, never edit a hook or a threshold to get a commit through, never commit directly to `main` or `dev`.
4. Do not commit or push unless the user asks. Before asking, run `npm run verify` and report the result honestly, including failures.
5. If the spec is ambiguous or conflicts with another doc, stop and ask; do not guess business rules.
6. Keep changes inside the feature's scope; list anything noticed outside it instead of fixing it silently.

## 9. Bypass policy

A hook may be bypassed only by the repository owner, only for a documented emergency, and the bypassing commit message must say why and link the follow-up fix. CI cannot be bypassed.
