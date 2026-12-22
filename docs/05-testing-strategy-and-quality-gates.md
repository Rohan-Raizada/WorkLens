# 05. Testing and Quality Plan

Goal: **every scenario in every feature spec is covered by an automated test, and CI proves it.** Coverage percentage alone does not prove that; scenario traceability does.

## 1. Test pyramid

| Layer | Tooling | What it proves | Share |
|---|---|---|---|
| Backend unit | xUnit, NSubstitute, Shouldly (or AwesomeAssertions), AutoFixture/Bogus builders | Domain rules, rule chains, strategies, calculators, validators, services with fakes | about 60% |
| Backend integration (data) | xUnit + real SQL Server (CI service container; locally LocalDB or a dev instance) | EF mappings, specifications, filters, soft delete, concurrency, indexes, migrations | about 15% |
| Backend API integration | `WebApplicationFactory`, real DB, `Respawn` to reset | Full HTTP behaviour: auth, permissions, ProblemDetails, audit rows, outbox rows | about 10% |
| Architecture | NetArchTest | Layering, naming, permission on every endpoint, no `DateTime.UtcNow` | small, strict |
| Frontend unit | Vitest | Utilities, hooks, Zod schemas, mappers, constants | about 10% |
| Frontend component | Vitest + React Testing Library + MSW + `jest-axe` | Rendering, forms, permission gating, states (loading, empty, error, forbidden), accessibility | about 20% |
| Contract | OpenAPI diff check + generated client compile | API and UI cannot drift silently | CI gate |
| End-to-end | Playwright (Chromium; Firefox and WebKit nightly) | Critical journeys per role through the real stack | about 5% |
| Non-functional | k6 (load), OWASP ZAP baseline (security), Stryker.NET and Stryker JS (mutation) | Performance targets, common vulnerabilities, test strength | scheduled |

No Docker is installed on the current development machine, so Testcontainers is not the default. The suite reads the connection string from configuration; locally it uses LocalDB (the `MSSQLLocalDB` instance exists) and CI uses a SQL Server service container. If Docker is added later, switching to Testcontainers is a one-file change.

## 2. Scenario traceability (how "all scenarios covered" is enforced)

1. Each feature spec has a scenario table with IDs such as `LOG-S07`.
2. Every test that proves a scenario carries its ID:
   - C#: `[Trait("Scenario", "LOG-S07")]`
   - TypeScript: the ID is in the test title, `it('LOG-S07: rejects a log above the 24h daily limit', ...)`
3. A script (`tools/check-scenarios`) parses `docs/features/*.md` and the test projects and **fails CI** if a scenario ID has no test, or a test references an unknown ID.
4. The script outputs a traceability matrix (`scenario -> test files -> status`) attached to every PR and published on the docs site. Reviewers read it instead of trusting a claim.
5. A scenario can be marked `deferred` with a ticket link; the gate allows only that.

## 3. Quality gates (CI fails below these)

| Gate | Threshold |
|---|---|
| Backend line coverage: Domain and Application | 95% lines, 90% branches |
| Backend line coverage: Api and Infrastructure | 80% |
| Frontend coverage: `shared/`, schemas, hooks | 90% |
| Frontend coverage: features | 85% |
| Changed-code (diff) coverage | 90% |
| Mutation score (Domain rules, calculators, report metrics) | 80% (scheduled, not per PR) |
| Scenario traceability | 100% of non-deferred scenarios |
| Lint / analyzers / typecheck / format | 0 warnings |
| Vulnerable or deprecated packages | none high or critical |
| Accessibility (axe) on every page component test | 0 serious or critical |
| Flaky tests | 0 (a test that flakes is quarantined within a day and fixed in a week) |

## 4. Conventions

**Backend test names:** `Method_Condition_ExpectedResult`, for example `Evaluate_TotalWouldExceed24Hours_ReturnsDailyLimitError`. One behaviour per test, Arrange/Act/Assert, no logic (loops or ifs) in tests.

**Builders and data:** `TestData` builders with sensible defaults (`new WorkLogBuilder().OnDate(d).WithMinutes(90).Build()`); no shared mutable fixtures; every integration test creates its own data and the database is reset between tests (Respawn).

**Time:** a `FakeClock` is injected everywhere; tests never depend on the real date. Boundary dates (year end, DST change, leap day, week start) have dedicated cases.

**Permissions:** a parameterised test per endpoint asserts 401 without a token, 403 without the permission, 200/2xx with it, and that data scope is respected (a manager cannot read another team's data). Generated from the endpoint list so a new endpoint gets the test automatically.

**Frontend:** query by role and label (what a user sees), not by CSS class or test id unless unavoidable; MSW handlers per scenario; user events via `@testing-library/user-event`.

**What is not tested:** framework behaviour, trivial getters, generated code. Excluded from coverage by attribute or config, with a comment.

## 5. Scenario classes every feature must consider

The specs list the concrete scenarios. This checklist is used in review to challenge them:

1. Happy path, minimal and maximal valid input
2. Each validation rule at, below and above its limit
3. Required, optional, null, empty, whitespace-only, very long, Unicode and emoji text
4. Authentication missing or expired; permission missing; data-scope violation (other user, other team, other project)
5. Entity not found, soft-deleted, archived, or in a state that forbids the action
6. Duplicate and idempotent retries (double click, replayed request)
7. Concurrency: two users edit the same row; stale `rowversion`
8. Date and time: today, yesterday, future, week boundary, month end, year end, DST change, different office time zone, leap day
9. Totals and rounding: zero, one, many, and large sets; division by zero
10. Cascade effects: deactivated employee, archived project, cancelled event, rescinded leave
11. Audit entry written; notification and outbox row created exactly once
12. Pagination: first, middle, last, empty, page beyond the end, sort stability
13. UI states: loading, empty, error, forbidden, offline, slow network
14. Accessibility: keyboard path, focus return after dialogs, screen-reader labels
15. Failure of a dependency (email down, database timeout) leaves data consistent

## 6. End-to-end journeys (Playwright, run on every merge to `main`)

| Journey | Roles |
|---|---|
| Login, forced password change, logout, session expiry and refresh | all |
| Admin creates a developer account; developer signs in with the temporary password, sets their own and signs in again | ADM, DEV |
| Manager creates a project, adds members, creates and assigns tasks | MGR |
| Developer logs time, edits within window, is refused outside it | DEV |
| Developer raises a blocker; manager sees the escalation; resolves it | DEV, MGR |
| Admin creates an event; developers register; attendance creates logs; cancel removes them | ADM, DEV |
| Developer applies for leave; manager approves; expected hours drop | DEV, MGR |
| Developer submits the week; manager returns, then approves; week locks | DEV, MGR |
| Weekly summary, project report and utilization match seeded numbers; CSV export matches the screen | MGR, REV |
| Permission walls: a user visits URLs they should not and sees the 403 page, with no data leaked | all |

E2E uses a seeded, deterministic dataset and a login helper that sets the session directly, so only the login journey exercises the login screen.

## 7. CI/CD pipeline

```mermaid
flowchart LR
    A[PR opened] --> B[Restore + build, warnings as errors]
    B --> C[Lint + format + typecheck]
    C --> D[Unit tests + coverage]
    D --> E[Integration tests on SQL Server]
    E --> F[Scenario traceability + OpenAPI diff]
    F --> G[Security: dependency audit, secret scan, SAST]
    G --> H[Build artifacts]
    H --> I{Merge to main?}
    I -->|yes| J[Deploy Dev + Playwright E2E]
    J --> K[Manual promote UAT]
    K --> L[Manual promote Prod + migrations]
```

Nightly: full E2E on three browsers, k6 load test against Dev, OWASP ZAP baseline scan, mutation tests, dependency update PRs.

## 8. Non-functional test plan

| Area | Check | Target |
|---|---|---|
| Performance | k6 against seeded 10,000 employees and 1,000,000 logs | list p95 under 300 ms; report p95 under 2 s; export of a quarter queued and completed under 60 s |
| Security | ZAP baseline, authz tests, JWT tamper/expiry tests, brute-force lockout, IDOR checks on every `{id}` route | no high findings |
| Resilience | email provider down, DB timeout, duplicate job run | consistent data, no duplicate emails |
| Migration | apply all migrations to an empty DB and to a copy of the previous release schema | success, and the app passes smoke tests |
| Accessibility | axe in component tests; manual screen-reader pass per release | WCAG 2.2 AA |
| Browser support | latest two versions of Chrome, Edge, Firefox, Safari | E2E smoke on each |
| Observability | a failing request can be traced from the UI error to the log by correlation ID | verified in UAT |

## 9. Test data

- **Reference seed (every environment):** only the permission catalog and the protected System Administrator role (plus the bootstrap admin from configuration). Categories, activity types, offices, leave types, blocker types, holidays and business roles are **not** seeded; they are created through the application services.
- **Demo seed (non-prod):** applies the suggested sets (CFG-07), an office, this year's holidays and the Developer, Manager, Admin/HR and Reviewer roles, all created through the same services as the screens, then 3 teams, 40 employees, 8 projects, 6 months of logs, events, leave and holidays, with known totals so report tests can assert exact numbers.
- Seed data is code-reviewed and versioned; the demo seed is deterministic (fixed random seed).
