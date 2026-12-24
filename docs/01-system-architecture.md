# 01. Architecture

## 1. Guiding principles

1. **Boring technology, strict discipline.** Mainstream, well-supported libraries; the quality comes from consistency, not novelty.
2. **Permission-based security, deny by default.** Every endpoint declares a permission. An endpoint without one fails the build (architecture test).
3. **One source of truth.** Permissions, error codes, enums and routes are defined once and shared (generated to the frontend). No magic strings or numbers anywhere.
4. **Business rules live in the domain/application layer, never in controllers or React components.**
5. **Testability first.** Every rule is a small class with injected dependencies and a clock, so it is testable without a database.
6. **Evolvable.** A modular monolith with clear module boundaries. It can be split later; it should not start split.

## 2. Decisions (ADR summary)

| # | Decision | Why | Alternatives considered |
|---|---|---|---|
| 1 | **Modular monolith**, one deployable API, one SPA | Internal tool, small team; microservices would add cost with no benefit | Microservices (rejected: operational overhead) |
| 2 | **Clean Architecture** (Domain, Application, Infrastructure, Api) | Dependency rule keeps rules independent of EF/HTTP | N-tier with EF in services (harder to test) |
| 3 | **.NET 10 LTS**, ASP.NET Core controllers | LTS, SDK 10 already installed; controllers give filters, conventions and OpenAPI maturity | Minimal APIs (fine, but conventions and filters are more work) |
| 4 | **EF Core + MySQL 8.0** (Microting provider); Dapper only for heavy read models in reports | Strong migrations; MySQL is available locally and viewable in the team's tools | PostgreSQL (equally good; changeable behind the provider) |
| 5 | **No MediatR**; use plain application services plus a small generic pipeline | MediatR is now commercial; services are easier to follow for a team of this size | MediatR/Wolverine |
| 6 | **Result pattern** (`Result<T>` with `Error`) for expected failures; exceptions only for the unexpected | Predictable flow, cheap, testable | Exceptions for control flow |
| 7 | **Permission-based RBAC** with roles as permission bundles in the DB | Roles change; permissions in code do not | Hard-coded role checks |
| 8 | **JWT access token (15 min) + rotating refresh token in httpOnly, Secure, SameSite=Strict cookie** | Limits XSS exposure and allows revocation | Long-lived JWT in localStorage (rejected) |
| 9 | **Transactional outbox** for emails and notifications | No lost or duplicated messages | Send inline (loses on failure) |
| 10 | **Audit via EF `SaveChanges` interceptor** | Cannot be forgotten by a developer | Manual audit calls |
| 11 | **Vite + React 19 + TypeScript (strict)**, TanStack Query for server state, React Hook Form + Zod for forms | Current, light and well supported | Redux for server data (unneeded) |
| 12 | **MUI** as the base component library, wrapped by our own shared components | Accessible, themeable, data-heavy widgets | Tailwind + Radix (more assembly) |
| 13 | **Monorepo** with `backend/` and `frontend/` | One PR can change the API and its screen; one CI | Two repos |

Each decision is recorded as a short ADR file in `docs/adr/` when it is first implemented.

## 3. System context

```mermaid
flowchart LR
    U[Users: Developer, Manager, Admin, Reviewer] -->|HTTPS| SPA[React SPA]
    SPA -->|REST /api/v1 + JWT| API[ASP.NET Core API]
    API --> DB[(MySQL)]
    API --> SMTP[SMTP / email provider]
    API --> LOGS[(Log sink: Seq / App Insights)]
    JOBS[Background jobs: same host] --> DB
    JOBS --> SMTP
```

## 4. Backend structure

```
backend/
  src/
    WorkLens.Domain/            entities, value objects, enums, domain rules, domain events
    WorkLens.Application/       use cases (services), DTOs, validators, interfaces, rule chains, strategies
    WorkLens.Infrastructure/    EF Core DbContext, configurations, repositories, migrations, email, jobs, clock
    WorkLens.Api/               controllers, filters, middleware, DI composition, OpenAPI, auth
    WorkLens.Shared/            Result, Error, PagedResult, constants shared by all layers (no dependencies)
  tests/
    WorkLens.Domain.Tests/
    WorkLens.Application.Tests/
    WorkLens.Infrastructure.Tests/   (repository and query tests on a real MySQL)
    WorkLens.Api.IntegrationTests/   (WebApplicationFactory, end-to-end HTTP)
    WorkLens.Architecture.Tests/     (NetArchTest: dependency rules, naming, permissions on endpoints)
```

**Dependency rule:** Api -> Application -> Domain. Infrastructure -> Application and Domain. Domain depends on nothing. Application depends only on Domain and Shared.

### 4.1 Generic building blocks (write once, reuse everywhere)

| Building block | Purpose |
|---|---|
| `BaseEntity<TId>`, `AuditableEntity`, `ISoftDeletable`, `IConcurrencyAware` | Id, created/updated by and at, soft delete, `RowVersion` |
| `IRepository<TEntity>` and `EfRepository<TEntity>` | Get, add, update, remove; no `IQueryable` leaks outside Infrastructure |
| `ISpecification<TEntity>` (+ `PagedSpecification`) | Reusable, testable filters, sorting and includes |
| `PagedResult<T>`, `PageRequest`, `SortRequest` | One paging contract for all lists |
| `Result<T>`, `Error`, `ErrorType` | Expected failures with stable codes |
| `IRule<TContext>` chain, `RuleRunner<TContext>` | Validation and business-rule chains (work log rules, task transition rules) |
| `ICrudService<TEntity, TCreate, TUpdate, TResponse>` base | Generic CRUD where a feature is plain CRUD (categories, activity types, holidays, teams); features with real behaviour use their own service |
| `ApiControllerBase`, `CrudControllerBase<...>` | Consistent route, versioning, result-to-HTTP mapping |
| `[HasPermission(Permissions.X)]` | Authorisation attribute resolved by a custom policy provider |
| `IClock`, `ICurrentUser`, `IUnitOfWork` | Abstractions that make time, identity and transactions testable |
| `IReportDefinition<TFilter, TRow>` + `IReportExporter` | Each report is a definition; CSV/PDF are exporters |
| `ITimeCalculationStrategy`, `IUtilizationStrategy` | The strategies named in the proposal |

Generic is applied where behaviour is truly the same. We do not force a generic base on features with real rules (tasks, logs, timesheets); over-generic code is as bad as duplicated code.

### 4.2 Request pipeline

```mermaid
flowchart LR
    A[Request] --> B[Correlation ID + logging]
    B --> C[Rate limiter]
    C --> D[Authentication JWT]
    D --> E[Permission policy]
    E --> F[Model binding + FluentValidation]
    F --> G[Controller]
    G --> H[Application service]
    H --> I[Rules + domain]
    I --> J[Repository + UnitOfWork]
    J --> K[Audit interceptor + outbox]
    H --> L[Result to ProblemDetails mapper]
```

### 4.3 Error contract

Every failure returns RFC 9457 `application/problem+json`:

```json
{
  "type": "https://worklens/errors/task-invalid-transition",
  "title": "Task status change not allowed",
  "status": 422,
  "errorCode": "TASK_INVALID_TRANSITION",
  "traceId": "00-...",
  "errors": { "status": ["TASK_INVALID_TRANSITION"] }
}
```

`errorCode` values are members of an `ErrorCodes` constants class. The frontend maps codes to translated messages, so the server never sends display prose that the UI depends on.

## 5. Data architecture

- **Keys:** `Guid` version 7 (`Guid.CreateVersion7()`, time-ordered, generated in the application so the ID is known before save and the audit trail can reference it) for aggregates; `int` for small lookup tables.
- **Enums stored as strings** (`HasConversion<string>()`) with a check constraint, so the data is readable and safe against reordering.
- **Dates:** instants as `datetimeoffset` in UTC; business days as `date` (`DateOnly`). A work log belongs to a **work date**, never derived from a timestamp at report time.
- **Soft delete** (`IsDeleted`, `DeletedAt`, `DeletedBy`) with a global query filter; unique indexes apply to non-deleted rows only, through a generated `ActiveMarker` column (MySQL has no filtered indexes).
- **Concurrency:** an application-managed `RowVersion` value on mutable aggregates; a stale update returns 409 with the current state.
- **Money-free, but precision matters:** durations are stored as integer **minutes**, never floating hours.
- **Indexes:** designed from the report queries first (`work_logs(employee_id, work_date)`, `work_logs(task_id)`, `tasks(project_id, status)`, `blockers(status, raised_at)`).
- **Tables:** the six core tables from the proposal plus `teams`, `project_members`, `activity_types`, `company_events`, `event_participations`, `leaves`, `holidays`, `offices`, `timesheets`, `task_status_history`, `roles`, `permissions`, `role_permissions`, `employee_roles`, `refresh_tokens`, `password_reset_tokens`, `notifications`, `outbox_messages`, `audit_logs`, `settings`, `recurring_templates`.
- **Migrations:** code-first, one migration per change, reviewed like code; seed is idempotent and minimal: the permission catalog, the System Administrator role and the bootstrap admin (every environment), plus demo data (non-production only). All business reference data is created in the UI by role access (see decision A10 in 07-decisions-and-open-questions.md).

## 6. Frontend structure

```
frontend/
  src/
    app/                 providers, router, theme, query client, error boundary
    shared/
      components/        the shared component library (see 02-coding-standards-and-tooling.md)
      hooks/             useDebounce, usePagination, usePermission, useConfirm, useDisclosure
      lib/               apiClient, date utils, formatters, error mapper
      constants/         routes, queryKeys, storageKeys, permissions (generated), errorCodes (generated)
      types/             enums and shared types (generated from OpenAPI where possible)
    features/
      authentication/ employees/ projects/ tasks/ work-logs/ company-events/ leave-requests/
      blockers/ timesheets/ reports/ dashboards/ notifications/ administration/ audit-log/
      (folder names follow the glossary in 08-naming-conventions.md)
        api/             endpoint functions + TanStack Query hooks
        components/      feature-only components
        pages/           route-level components (thin: compose shared + feature components)
        schemas/         Zod schemas
        __tests__/
    test/                test utilities, MSW handlers, factories
  e2e/                   Playwright specs
```

- **API client:** one typed client generated from the backend OpenAPI document (`openapi-typescript`), wrapped with auth refresh, correlation ID and ProblemDetails mapping. No feature calls `fetch` directly.
- **State:** server state in TanStack Query; form state in React Hook Form; UI state local. No global store unless a real need appears.
- **Routing:** `React Router` data router; route table built from a `ROUTES` constant with a `requiredPermission` per route; lazy-loaded per feature.
- **Permissions in the UI:** `<PermissionGate permission={Permissions.Tasks.Manage}>` and `usePermission()`. The UI hides what a user cannot do; the API still enforces it.

## 7. Security architecture

| Area | Measure |
|---|---|
| Passwords | Argon2id or PBKDF2 via ASP.NET Identity hasher with strong parameters; policy from settings; breached-password check optional (P3) |
| Tokens | 15-minute JWT, rotating refresh token (hashed in DB), family revoke on reuse |
| Transport | HTTPS only, HSTS |
| Browser | CSP, `X-Content-Type-Options`, `Referrer-Policy`, `frame-ancestors none`; strict CORS to the SPA origin only |
| CSRF | Refresh cookie is SameSite=Strict and only usable at `/auth/refresh`; access token travels in the `Authorization` header |
| Input | Validation on every request, parameterised queries only (EF), output encoding by React |
| Abuse | Rate limits on login, password reset, export; lockout |
| Secrets | User-secrets locally, environment/Key Vault in deployment; never in the repo (secret scanning in CI) |
| Dependencies | `dotnet list package --vulnerable` and `npm audit` in CI; Dependabot |
| Data exposure | DTOs only (no entities in responses), field-level scoping by permission, PII not written to logs |
| Audit | Every write recorded: who, when, what, old and new values |

## 8. Cross-cutting runtime concerns

- **Observability:** Serilog structured logs with `CorrelationId`, `UserId` (not email); OpenTelemetry traces and metrics; `/health/live` and `/health/ready` (DB check).
- **Background work:** hosted services with a lock so only one instance runs a job (blocker escalation, missing-log reminders, outbox dispatcher, timesheet reminders).
- **Configuration:** strongly typed options classes with validation on start-up (`ValidateOnStart`); business thresholds are database settings (admin editable) cached with invalidation, not config files.
- **Time:** all code takes `IClock`; there is no `DateTime.Now`/`UtcNow` outside the clock (analyzer rule).
- **Performance targets:** list endpoints under 300 ms p95 at 10,000 employees x 1,000,000 logs; report endpoints under 2 s p95 for a quarter's range, with async CSV export above a threshold.

## 9. Environments and delivery

| Environment | Purpose | Data |
|---|---|---|
| Local | Development | Demo seed |
| CI | Build, test, lint on every PR | Ephemeral MySQL (service container) |
| Dev | Integrated main branch | Demo seed |
| UAT | Business sign-off | Anonymised sample |
| Prod | Live | Real |

Pipeline (details in `05-testing-strategy-and-quality-gates.md`): restore, build with warnings as errors, lint, unit tests, integration tests, coverage gate, scenario-traceability check, security scans, build artifacts, deploy to Dev on merge to `main`, manual promotion to UAT and Prod with migrations applied as a separate, reviewed step.
