# 02. Engineering Standards

**Companion documents (read together):** [08-naming-conventions.md](08-naming-conventions.md) for how everything is named, and [09-clean-code-guidelines.md](09-clean-code-guidelines.md) for the rules taken from the *Clean Code* book (small functions, comments, error handling, boundaries, tests, smells checklist). Where this document and those two overlap, the stricter rule applies.

These are enforced by tooling wherever possible (analyzers, ESLint, architecture tests, CI gates). A rule that relies only on reviewers will eventually be missed.

## 1. Rule zero: no magic values

No hard-coded strings or numbers in logic. Anything that is a **name, code, key, route, role, permission, status, message, limit or format** is a constant or an enum.

### Backend

| What | Where | Example |
|---|---|---|
| Statuses and kinds | `enum` in `Domain/Enums`, stored as string | `ProjectTaskStatus.InProgress` |
| Permission codes | `static class Permissions` with nested classes | `Permissions.Tasks.Manage` = `"tasks.manage"` |
| Error codes | `static class ErrorCodes` | `ErrorCodes.Task.InvalidTransition` |
| Policy and claim names | `static class AuthConstants` | `AuthConstants.ClaimTypes.Permission` |
| Cache keys | `static class CacheKeys` (methods that build the key) | `CacheKeys.PermissionsFor(userId)` |
| Setting keys and defaults | `static class SettingKeys` + `SettingDefaults` | `SettingKeys.DailyHoursWarning` |
| Limits | `static class Limits` or per-entity `...Limits` | `TaskLimits.TitleMaxLength = 200` |
| Route templates | `static class ApiRoutes` | `ApiRoutes.Tasks.ById` |
| Log event ids and message templates | `static partial class Log` using `[LoggerMessage]` | source-generated logging |
| Date and number formats | `static class Formats` | `Formats.IsoDate` |
| SQL and table names | EF configuration constants | `TableNames.WorkLogs` |

- Use `const` for compile-time values, `static readonly` for others, `enum` for closed sets, `[Flags]` only when the combinations are meaningful.
- Enums have an explicit `None/Unknown = 0` only when "unset" is a real state. Never persist or serialise an enum by its integer value; use `JsonStringEnumConverter` and `HasConversion<string>()`.
- Validation and user messages use **resource keys** (`ValidationMessages.TitleRequired`), not literals.
- **Enforced by:** Roslyn analyzers (S1192 duplicated string literals, CA1303, `no magic numbers` via SonarAnalyzer S109), plus an architecture test that fails if a controller action lacks `[HasPermission]` or `[AllowAnonymous]`.

### Frontend

| What | Where |
|---|---|
| Routes | `shared/constants/routes.ts` (`ROUTES.tasks.detail(id)`) |
| Query keys | `shared/constants/queryKeys.ts` (key factories per feature) |
| API paths | `shared/constants/endpoints.ts` |
| Permissions and error codes | `shared/constants/permissions.ts`, `errorCodes.ts` (generated from backend, never edited by hand) |
| Enums | `as const` objects plus a derived union type: `export const ProjectTaskStatus = {...} as const; export type ProjectTaskStatus = typeof ProjectTaskStatus[keyof typeof ProjectTaskStatus]` |
| UI text | message keys in `locales/en/*.json`, read with `t('tasks.form.titleLabel')` |
| Storage keys, limits, debounce times, page sizes | `shared/constants/*.ts` |
| Test ids | `shared/constants/testIds.ts` |

**Enforced by:** ESLint (`no-magic-numbers`, `react/jsx-no-literals` with allow-list, `no-restricted-syntax` against string literals in `navigate(...)`, `useQuery({ queryKey: [...] })` and `permission=` props).

## 2. Backend code standards

1. **Language level:** C# 14 / .NET 10, `Nullable` enabled, `ImplicitUsings` enabled, `TreatWarningsAsErrors` true, `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild` true.
2. **Analyzers:** `Microsoft.CodeAnalysis.NetAnalyzers`, `SonarAnalyzer.CSharp`, `StyleCop.Analyzers` (docs rules relaxed), `Meziantou.Analyzer`, `AsyncFixer`. Rules are configured in `.editorconfig`; suppressions need a comment with a reason.
3. **Formatting:** `.editorconfig` is the contract; `dotnet format --verify-no-changes` runs in CI and in the pre-commit hook.
4. **Naming:** PascalCase types and members, `I` prefix for interfaces, `Async` suffix on async methods, no abbreviations except well known (`Id`, `Dto`). Files match the type name; one top-level type per file.
5. **Layering:** controllers are thin (bind, authorise, call one service method, map the result). No business rule, no EF type and no `HttpContext` use outside the Api layer.
6. **Services:** one public method = one use case. Return `Result<T>`; never return `null` to mean "failed". `CancellationToken` on every async method that does I/O.
7. **DTOs:** records, immutable, with validators (`AbstractValidator<T>`). Entities are never serialised. Mapping is explicit (mapper classes or `Mapster` with compile-time checks), never reflection by convention in hot paths.
8. **Dependency injection:** constructor injection only; no service locator; lifetimes reviewed (no scoped in singleton). Registration is grouped per module in `AddXxxModule()` extension methods.
9. **Async:** no `.Result`/`.Wait()`; no `async void`; `ConfigureAwait` not needed in ASP.NET Core.
10. **Exceptions:** custom exceptions only for programmer errors and infrastructure failures; the global handler turns them into 500 ProblemDetails without leaking details.
11. **Logging:** structured templates via `[LoggerMessage]`; never log secrets, tokens, or passwords; do not log whole DTOs.
12. **Comments:** explain *why*, not *what*. Public API gets XML docs (feeds OpenAPI).
13. **Method size (Clean Code ch. 3):** target under 20 lines and hard limit 30 (analyzer-enforced), cyclomatic complexity under 10, at most 3 method parameters (group related ones into a request or value object), no boolean flag parameters, constructor parameters under 5 (a signal that the class has too many responsibilities).
14. **Time and randomness:** `IClock`, `IGuidGenerator`, `IRandom` abstractions so tests are deterministic.

### Domain rule pattern (example shape)

```
interface IWorkLogRule { RuleResult Evaluate(WorkLogContext ctx); }   // one class per rule
DailyHoursLimitRule, DailyHoursWarningRule, NoFutureDateRule, EditWindowRule,
LeaveDayRule, OverlapRule, DuplicateEntryRule, TaskStateRule, ...
RuleRunner<WorkLogContext> runs all registered IWorkLogRule and aggregates errors and warnings.
```

Adding a rule = add one class and one test; no existing code changes (open/closed).

## 3. Frontend code standards

1. **TypeScript:** `strict`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes`; no `any` (lint error), no non-null `!` without a comment.
2. **Components:** function components, one per file, named exports, props typed with an interface named `<Component>Props`. Keep a component under about 150 lines; extract hooks for logic.
3. **Pages are thin:** a page composes shared components and feature hooks. No `fetch`, no business rules.
4. **Data fetching:** only through generated client + feature hooks (`useTasks`, `useCreateTask`). Mutations invalidate by query-key factory.
5. **Forms:** React Hook Form + Zod schema; the schema is the single source for validation and types; server validation errors map to fields.
6. **Styling:** the theme tokens (colour, spacing, typography) from one theme file; no inline hex colours or pixel values in feature code.
7. **Accessibility:** semantic elements, labelled controls, focus management in dialogs, keyboard operation, colour contrast; `jsx-a11y` plus axe checks in component tests.
8. **Performance:** route-level code splitting, list virtualisation above 200 rows, memoise only with evidence, debounce search inputs.
9. **Errors:** a single `ErrorBoundary` per route, `ProblemDetails` mapped to user-friendly text by error code.
10. **File and folder naming:** `PascalCase.tsx` for components, `camelCase.ts` for modules, `kebab-case` for folders only at feature level as agreed (`features/work-logs`).

## 4. Shared frontend components (build first, reuse everywhere)

Built on MUI, documented and visually tested in **Storybook**, each with unit tests and an accessibility test.

| Group | Components |
|---|---|
| Layout | `AppShell`, `SidebarNav`, `TopBar`, `PageHeader`, `PageSection`, `Breadcrumbs`, `Tabs` |
| Data display | `DataTable` (server paging, sorting, selection, column visibility, empty/error/loading states), `StatusBadge`, `StatCard`, `Timeline`, `KeyValueList`, `Avatar`, `Tag`, `ProgressBar`, `EmptyState`, `ErrorState`, `Skeleton` |
| Charts | `BarChart`, `DonutChart`, `LineChart`, `StackedBarChart` (one wrapper library, one theme) |
| Forms | `FormField`, `TextField`, `NumberField`, `SelectField`, `AsyncSelect` (search and paginate), `MultiSelect`, `DatePicker`, `DateRangePicker`, `TimePicker`, `DurationInput` (h:mm, minute increments), `TextArea`, `Checkbox`, `RadioGroup`, `Switch`, `FileDrop`, `FormActions` |
| Feedback | `ConfirmDialog`, `Modal`, `Drawer`, `Toast` provider, `InlineAlert`, `Spinner`, `LoadingOverlay` |
| Navigation and access | `PermissionGate`, `ProtectedRoute`, `RoleAwareMenu` (reads permissions), `NotFound`, `Forbidden` |
| Domain widgets (shared across features) | `WeekGrid`, `CalendarView`, `EmployeePicker`, `ProjectPicker`, `TaskPicker`, `CategoryPicker`, `HoursSummary`, `BlockerChip`, `FilterBar`, `ExportButton` |

Rules: a component enters `shared/` when it is used by two or more features; before that it stays in its feature. Shared components do not import from `features/`.

## 5. Linting and static analysis

### Frontend (ESLint 9 flat config + Prettier)

- `typescript-eslint` (type-checked, strict), `eslint-plugin-react`, `react-hooks` (exhaustive-deps as error), `jsx-a11y`, `import` (order, no cycles, no deep imports across features), `eslint-plugin-unicorn` (selected), `sonarjs`, `testing-library`, `vitest`, `eslint-plugin-boundaries` (features may not import each other; shared may not import features).
- Custom rules (via `no-restricted-syntax`/`no-restricted-imports`): no raw `fetch`/`axios` outside `shared/lib/apiClient`; no string-literal routes; no role-name comparisons (`user.role === '...'`).
- `--max-warnings 0` in CI. `tsc --noEmit` in CI.
- Prettier owns formatting; ESLint formatting rules are off.

### Backend

- Analyzers as in section 2, all warnings are errors in CI.
- `dotnet format --verify-no-changes`.
- Architecture tests (NetArchTest): layer dependencies, `Controllers` end with `Controller` and carry a permission attribute, services return `Result`, no `DateTime.UtcNow` outside the clock, no `public` setters on entities, enums are not persisted as integers.
- `dotnet list package --vulnerable --include-transitive` and `--deprecated`.

### Git hooks and CI

- **Husky + lint-staged** (frontend: ESLint, Prettier, typecheck on changed files; backend: `dotnet format` on changed files), commit message check (`commitlint`, Conventional Commits: `feat(tasks): TSK-05 enforce transition rules`).
- CI repeats everything (hooks can be skipped, CI cannot).

## 6. Git workflow

- `main` is always releasable and protected: PR required, 1 reviewer minimum (2 for security-sensitive areas), all checks green, branch up to date, no force-push.
- Branches: `feature/<ID>-short-name`, `fix/<ID>-short-name`, `chore/...`. Small PRs (under about 400 changed lines excluding generated code).
- Squash merge with a Conventional Commit title. Tag releases `vMAJOR.MINOR.PATCH` (SemVer); generate a changelog from commits.
- PR template: feature ID, what and why, screenshots for UI, test evidence (scenario IDs covered), migration notes, security/permission impact, checklist.

## 7. Definition of Ready and Definition of Done

**Ready:** feature spec exists in `docs/features/`; wireframe and flow agreed; permissions identified; scenarios listed; API contract drafted; dependencies known.

**Done (all must be true):**

1. Code merged through a reviewed PR; no TODOs without a ticket.
2. Every scenario ID in the spec has a passing test carrying that ID (traceability check green).
3. Coverage gates met (section 3 of `05-testing-strategy-and-quality-gates.md`); no flaky tests.
4. Lint, analyzers, formatting and typecheck clean with zero warnings.
5. Permissions enforced on the API **and** reflected in the UI; a permission-denial test exists.
6. Audit entries verified for every write.
7. Accessibility check passes (axe, keyboard walk-through).
8. OpenAPI updated and frontend client regenerated.
9. Migration reviewed, reversible where practical, and tested on a copy of realistic data.
10. Docs updated (spec, ADR if a decision was made, changelog entry).
11. Demoed to the product owner against the acceptance scenarios.

## 8. Code review checklist (short form)

- Does it follow the layering and put the rule in the right place?
- Any literal that should be a constant/enum/resource key?
- Are all failure paths returning stable error codes?
- Is the permission and data-scope check present and tested?
- Is the query safe at scale (paging, indexes, no N+1)?
- Are tests written against behaviour with meaningful names, not implementation?
- Would a new joiner understand it in one read?
