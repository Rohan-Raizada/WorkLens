# 08. Naming Conventions

Names are the cheapest documentation and the most expensive thing to change later. The aim is simple: **someone who has never seen the project can tell what a file, class, method, table, endpoint or screen is for from its name alone, without opening it.**

This document applies the naming chapter of *Clean Code* (Robert C. Martin) and the smells N1 to N7 and G11, G24, G25 to the whole system: documents, backend, database, API, frontend, tests and Git. See [09-clean-code-guidelines.md](09-clean-code-guidelines.md) for the rest of the book.

## 1. The rules (apply everywhere)

| # | Rule | Meaning in practice |
|---|---|---|
| 1 | **Reveal intent** | The name answers why it exists, what it does and how it is used. `minutesLoggedToday` not `d` or `mins`. |
| 2 | **No disinformation** | Do not call a thing `List` if it is not one. Do not use names that differ by one letter or look alike. `ActiveEmployees` must contain only active employees. |
| 3 | **Make distinctions that mean something** | No noise words: `EmployeeData`, `EmployeeInfo`, `TaskObject`, `TheTask`. No number series: `task1`, `task2`. If two names differ, they must differ in meaning. |
| 4 | **Pronounceable** | You must be able to say it in a review. `generationTimestamp` not `genymdhms`. |
| 5 | **Searchable** | One-letter names and bare numbers are unsearchable. Use named constants and enums. Length of a name matches the size of its scope: short only in 3-line loops. |
| 6 | **No encodings** | No Hungarian notation (`strName`), no type prefixes, no `m_`. The one platform exception is `I` on C# interfaces (see section 10). |
| 7 | **No mental mapping** | Do not make readers translate `r` into "the url without host". Say what you mean. |
| 8 | **Classes are nouns, methods are verbs** | `WorkLogService`, `DailyHoursLimitRule`; `CreateWorkLog`, `ApproveTimesheet`. |
| 9 | **Do not be cute** | No jokes, slang, or culture-bound names (`HolyHandGrenade`, `Whack`). Say `DeleteItems`, not `Nuke`. |
| 10 | **One word per concept** | Pick one of fetch, retrieve, get and use it everywhere. We use `Get`, `List`, `Find`, `Create`, `Update`, `Remove` consistently (section 5). |
| 11 | **Do not pun** | One word, one meaning. If `Add` means "append to a collection" do not also use it for "create and save". Use `Insert` or `Create` for the latter. |
| 12 | **Use solution-domain names** for technical things | `Repository`, `Specification`, `Strategy`, `Factory`, `Validator`, `Builder`. Programmers know these. |
| 13 | **Use problem-domain names** for business things | `Timesheet`, `Blocker`, `Utilization`, `WorkDate`. Business people know these. |
| 14 | **Add meaningful context, but no gratuitous context** | `approvalStatus` instead of `status` where ambiguous; but no `WL` prefix on every class (`WorkLensWorkLog` adds nothing). |
| 15 | **Names say side effects** | A method that creates a missing record when asked to get it is `GetOrCreate...`, not `Get...`. |
| 16 | **Positive conditions** | `IsActive`, not `IsNotInactive`. Avoid negative names that force double negatives (G29). |
| 17 | **Units and kinds in the name when the type cannot say it** | `durationMinutes`, `limitInHours`, `workDate` (a calendar day) vs `createdAtUtc` (an instant). |
| 18 | **Consistent** (G11) | If you name a thing one way in one place, name it the same way everywhere. The glossary below is binding. |

## 2. Ubiquitous language (glossary)

One concept, one term, used in the UI, API, database, code, tests and documents.

| Concept | Term in code | Table | API path segment | UI label | Never call it |
|---|---|---|---|---|---|
| A person who works here and signs in | `Employee` | `employees` | `employees` | Employee | User, Staff, Member (except project member), Developer (a role in conversation only) |
| Unit of work assigned to someone | `ProjectTask` | `tasks` | `tasks` | Task | WorkItem, Ticket, Issue, `Task` alone (collides with `System.Threading.Tasks.Task`) |
| Lifecycle state of a task | `ProjectTaskStatus` | column `status` | `status` | Status | `TaskStatus` (collides with a .NET type), State, Stage |
| One entry of time spent | `WorkLog` | `work_logs` | `work-logs` | Work log / Log entry | Timesheet entry, Record, TimeEntry |
| Day a log belongs to | `WorkDate` (`DateOnly`) | `work_date` | `workDate` | Date | LogDate, Day |
| Kind of work | `WorkCategory` | `work_categories` | `work-categories` | Category | Type, Tag |
| Kind of company activity | `ActivityType` | `activity_types` | `activity-types` | Activity type | EventType (an event has an activity type) |
| Scheduled company occasion | `CompanyEvent` | `company_events` | `events` | Event | Function, Meeting (meetings are a category) |
| A person's relationship to an event | `EventParticipation` | `event_participations` | `participations` | Participation | Attendance (attendance is one field of it) |
| Request for time off | `LeaveRequest` | `leave_requests` | `leave-requests` | Leave | Vacation, TimeOff, Absence |
| Day the company is closed | `Holiday` | `holidays` | `holidays` | Holiday | Off-day |
| Week of time to submit and approve | `Timesheet` | `timesheets` | `timesheets` | Timesheet | WeeklyReport, Sheet |
| Something stopping work | `Blocker` | `blockers` | `blockers` | Blocker | Impediment, Issue |
| Hours the person should work that day | `ExpectedMinutes` | computed | `expectedMinutes` | Expected hours | Target, Quota |
| Share of available time spent on projects | `Utilization` | computed | `utilization` | Utilization | Productivity (never; judgmental and inaccurate) |
| Group of employees | `Team` | `teams` | `teams` | Team | Squad, Group |
| Office with its own calendar | `Office` | `offices` | `offices` | Office | Office, Site |
| Configurable value | `Setting` | `settings` | `settings` | Setting | Config, Option (reserved for .NET options classes) |

Adding or changing a term requires a PR that updates this table.

## 3. Documents and files

**Rule: a file name says what is inside. No codes, abbreviations or "misc".**

| Kind | Pattern | Examples |
|---|---|---|
| Planning docs | `NN-what-it-covers.md`, lower-case kebab | `03-feature-catalog-and-permission-matrix.md` |
| Feature specs | `<module-in-plain-words>.md` | `features/work-logs.md`, `features/leave-and-holidays.md`, `features/tasks.md` |
| Architecture decisions | `docs/adr/NNNN-decision-as-a-sentence.md` | `0007-use-permission-based-authorization.md` |
| Runbooks | `docs/runbooks/<situation>.md` | `restore-database-from-backup.md` |
| Scripts | verb-first | `check-scenario-coverage.ps1`, `generate-typescript-constants.mjs` |
| Test data and seed files | what they contain | `demo-employees.seed.json` |
| Screenshots and images | `<screen>-<state>.png` | `weekly-grid-with-validation-error.png` |

Scenario and feature IDs (`LOG-S07`, `LOG-03`) stay as short stable keys, but every file that contains them has a descriptive name, and every ID is defined next to a plain-English title.

## 4. Backend (C# / .NET)

### 4.1 Solution, projects, namespaces, folders

- Solution `WorkLens`; projects `WorkLens.Domain`, `.Application`, `.Infrastructure`, `.Api`, `.Shared`, and tests `WorkLens.<Layer>.Tests`.
- Namespace = folder path. **Organise by feature inside each layer**, not by technical type, so related things sit together:

```
WorkLens.Application/
  WorkLogs/
    WorkLogService.cs
    IWorkLogService.cs
    CreateWorkLogRequest.cs
    CreateWorkLogRequestValidator.cs
    WorkLogResponse.cs
    Rules/
      DailyHoursLimitRule.cs
      NoFutureWorkDateRule.cs
      EditWindowRule.cs
  Timesheets/
  Blockers/
```

- No `Helpers`, `Utils`, `Common`, `Misc`, `Managers` folders. If something does not fit a named concept, the design is not finished.

### 4.2 Type names and suffixes (the suffix tells the role)

| Role | Pattern | Example |
|---|---|---|
| Entity / aggregate | singular noun | `Employee`, `WorkLog`, `ProjectTask` |
| Value object | noun | `TimeRange`, `DurationMinutes`, `EmailAddress` |
| Enum | singular noun, never plural (except `[Flags]`) | `BlockerSeverity`, `LeaveDuration` |
| Request DTO | `<Verb><Noun>Request` | `CreateWorkLogRequest`, `RejectTimesheetRequest` |
| Response DTO | `<Noun>Response`, `<Noun>SummaryResponse` | `WorkLogResponse` |
| Validator | `<Request>Validator` | `CreateWorkLogRequestValidator` |
| Application service | `<Noun>Service` (one per aggregate/use-case group) | `TimesheetService` |
| Business rule | `<WhatItEnforces>Rule` | `DailyHoursLimitRule` |
| Strategy | `<Variant><Concept>Strategy` | `StartEndTimeCalculationStrategy` |
| Repository | `I<Noun>Repository` / `<Noun>Repository` | `IWorkLogRepository` |
| Specification | `<Noun><Condition>Specification` | `WorkLogsForEmployeeInWeekSpecification` |
| Controller | `<Noun>Controller` (plural resource) | `WorkLogsController` |
| EF mapping | `<Entity>Configuration` | `WorkLogConfiguration` |
| Options | `<Area>Options` | `JwtOptions` |
| Exception | `<WhatWentWrong>Exception` | `ConcurrencyConflictException` |
| Background job | `<Verb><Noun>Job` | `EscalateAgedBlockersJob` |
| Domain event | past tense | `TimesheetSubmitted`, `TaskCompleted` |
| Constants | plural noun or area | `Permissions`, `ErrorCodes`, `SettingKeys`, `ApiRoutes` |
| Test class | `<Subject>Tests` | `DailyHoursLimitRuleTests` |
| Test builder | `<Entity>Builder` | `WorkLogBuilder` |
| Test double | `Fake<Thing>`, `Stub<Thing>` | `FakeClock` |

**Words we do not use as a class name suffix on their own:** `Manager`, `Helper`, `Util`, `Handler`, `Processor`, `Data`, `Info`, `Base` (unless it is a real, used base class), `Impl`, `Wrapper`. They say nothing about responsibility. `ReportGenerator` is allowed because it generates reports and nothing else.

### 4.3 Members and variables

- Methods: PascalCase verb phrases. Async methods end with `Async`.
- Queries return a value and change nothing: `Get`, `Find` (may return nothing), `List`, `Count`, `Exists`, `Is...`, `Has...`, `Can...`.
- Commands change state and return nothing or a `Result`: `Create`, `Update`, `Remove`, `Submit`, `Approve`, `Return`, `Resolve`, `Cancel`.
- `Get...` never returns `null` (it returns the value or a `Result` failure); `Find...` returns `Option`/nullable and says so in the name.
- Private fields: `_camelCase` (the .NET convention; G24). Locals and parameters: `camelCase`. No abbreviations: `employee`, not `emp`; `timesheet`, not `ts`.
- Booleans start with `is`, `has`, `can`, `should`: `isLocked`, `hasOpenBlocker`.
- Collections are plural nouns: `blockers`, not `blockerList` (the type already says it is a list).
- A flag argument is a smell (F3): `Approve(timesheet, true)` becomes `ApproveTimesheet` and `ReturnTimesheet`.
- Constants: PascalCase (`MaxTitleLength`). Never `UPPER_CASE` in C#.
- Enum members: PascalCase (`InProgress`); serialised as `IN_PROGRESS` through a single naming policy, so the C# and the wire format never drift.

### 4.4 Generic type parameters

`TEntity`, `TId`, `TRequest`, `TResponse`, `TContext`: descriptive, `T`-prefixed, never a bare `T` unless there is exactly one and its role is obvious.

## 5. Verbs: one word per concept

| Intent | Use | Do not mix with |
|---|---|---|
| Read one that must exist | `Get` | Fetch, Retrieve, Load, Read |
| Read one that may not exist | `Find` | TryGet, Lookup (unless it is an out-parameter pattern) |
| Read many | `List` | GetAll, Fetch... |
| Create new | `Create` | Add (reserved for adding to an in-memory collection), Insert, Make, New |
| Change existing | `Update` | Modify, Edit, Change, Set |
| Delete | `Remove` (soft-delete is still `Remove`) | Delete, Destroy, Kill |
| Business transitions | the business verb: `Submit`, `Approve`, `Return`, `Lock`, `Unlock`, `Resolve`, `Escalate`, `Cancel`, `Register` | Process, Handle, Do, Execute |
| Check a rule | `Validate` (returns problems) / `Ensure` (throws or fails) | Check, Verify, Test |
| Convert | `To<Target>` / `From<Source>` | Map (only for mapper classes), Convert |

## 6. Database

| Object | Convention | Example |
|---|---|---|
| Table | `snake_case`, plural | `work_logs`, `event_participations` |
| Column | `snake_case`, singular, full words | `work_date`, `duration_minutes`, `approved_by_employee_id` |
| Primary key | `id` | `id` |
| Foreign key column | `<singular_referenced_table>_id`, or a role name plus `_id` when there are several | `project_id`, `assignee_employee_id` |
| Booleans | `is_` / `has_` | `is_deleted`, `has_attachment` |
| Instants | `_at_utc` | `created_at_utc`, `submitted_at_utc` |
| Calendar dates | `_date` | `work_date`, `start_date` |
| Durations | `_minutes` (integer) | `expected_minutes` |
| Enum columns | the concept, stored as the string value | `status`, `severity` |
| Primary key constraint | `pk_<table>` | `pk_work_logs` |
| Foreign key constraint | `fk_<child>_<parent>[_<role>]` | `fk_work_logs_tasks` |
| Index | `ix_<table>_<columns>` | `ix_work_logs_employee_id_work_date` |
| Unique index | `ux_<table>_<columns>` | `ux_employees_email` |
| Check constraint | `ck_<table>_<rule>` | `ck_work_logs_duration_minutes_positive` |
| Migration | `<UtcTimestamp>_<ImperativeSummary>` | `20270111_AddBlockerSeverityColumn` |

No abbreviations except `id`, `utc`. No reserved words as names. No prefixes such as `tbl_`.

## 7. HTTP API

| Item | Convention | Example |
|---|---|---|
| Base | `/api/v{version}/` | `/api/v1/` |
| Resource | kebab-case plural noun | `/work-logs`, `/leave-requests` |
| Sub-resource | nested only one level | `/projects/{projectId}/members` |
| Action that is not CRUD | a verb sub-path with `POST` | `POST /timesheets/{id}/submit`, `/approve`, `/return` |
| Path and query parameters | camelCase | `?fromDate=2027-01-04&pageSize=50` |
| JSON properties | camelCase | `workDate`, `durationMinutes` |
| Enum values on the wire | `UPPER_SNAKE_CASE` strings | `"status": "IN_PROGRESS"` |
| Dates | ISO 8601: `2027-01-04` for a work date, `2027-01-04T09:30:00Z` for an instant | |
| Error codes | `<AREA>_<WHAT_WENT_WRONG>` | `WORKLOG_DAILY_LIMIT_EXCEEDED`, `TASK_INVALID_TRANSITION` |
| Permission codes | `<resource>.<action>` lower-case | `timesheets.approve` |
| Custom headers | `X-` is avoided; use standard ones (`ETag`, `If-Match`, `Retry-After`); correlation is `traceparent` plus `X-Correlation-Id` | |
| OpenAPI operation id | `<verb><Noun>` | `createWorkLog`, `listBlockers` (becomes the generated client function name) |

## 8. Frontend (React / TypeScript)

| Item | Convention | Example |
|---|---|---|
| Feature folders | kebab-case, full words matching the glossary | `features/work-logs`, `features/company-events`, `features/leave-requests` |
| Component file and name | `PascalCase.tsx`, name equals file | `WeeklyTimesheetGrid.tsx` |
| Page (route component) | `<Subject>Page` | `TimesheetApprovalsPage.tsx` |
| Dialog / drawer | `<Action><Subject>Dialog` | `RaiseBlockerDialog.tsx` |
| Hook | `use<Thing>` | `useWorkLogsForWeek`, `usePermission` |
| Server-state hooks | `use<Verb><Noun>` | `useListBlockers`, `useCreateWorkLog` |
| Props type | `<Component>Props` | `StatusBadgeProps` |
| Form values type / schema | `<Form>FormValues` / `<form>Schema` | `RaiseBlockerFormValues`, `raiseBlockerSchema` |
| Event handler (defined) | `handle<Event>` | `handleSubmit` |
| Event prop (passed) | `on<Event>` | `onApprove` |
| Boolean | `is`, `has`, `can`, `should` | `isLoading`, `canApprove` |
| Constants | `UPPER_SNAKE` for primitives; `PascalCase` objects for enums | `DEFAULT_PAGE_SIZE`, `ProjectTaskStatus.InProgress` |
| Query key factory | `<feature>Keys` | `workLogKeys.week(employeeId, weekStart)` |
| Utility modules | `camelCase.ts`, named for the single thing they do | `formatDuration.ts`, `getWeekRange.ts` (not `utils.ts`, not `helpers.ts`) |
| Test / story | `<Subject>.test.tsx`, `<Subject>.stories.tsx` next to the file | |
| i18n keys | `<feature>.<screen>.<element>` | `workLogs.weekGrid.saveButton` |
| CSS / theme tokens | semantic, not visual | `color.status.danger`, not `color.red500` |
| Test ids | from `testIds.ts`, `<feature>-<element>` | `work-log-save-button` |

## 9. Tests, Git, configuration

- **Test method:** `Method_Condition_ExpectedResult`. It reads as a sentence and the failing name tells you what broke: `Evaluate_TotalWouldExceed24Hours_ReturnsDailyLimitError`.
- **Frontend test title:** the scenario ID, then plain language: `LOG-S07: shows the daily limit error when total exceeds 24 hours`.
- **Branches:** `feature/LOG-03-weekly-grid-entry`, `fix/TMS-02-return-keeps-comments`.
- **Commits:** Conventional Commits with the feature ID: `feat(work-logs): LOG-03 add weekly grid entry`.
- **Settings keys:** dotted camelCase, area first: `worklog.minuteIncrement`, `timesheet.unlockWindowDays`.
- **Environment variables:** `WORKLENS__<Section>__<Key>` (double underscore binds to .NET configuration sections).
- **CI jobs and pipeline files:** say what they do: `build-and-test-backend`, `lint-and-test-frontend`, `check-scenario-coverage`.

## 10. Where we deliberately follow the platform over the book

The book (written for Java) argues against the `I` interface prefix, against member prefixes, and for exceptions over return codes. Where a platform convention is strong, *Clean Code* itself says to follow standard conventions (G24) and be consistent (G11).

| Topic | Book says | We do | Why |
|---|---|---|---|
| Interface prefix | Leave interfaces plain, put the decoration on the implementation | C#: `IWorkLogRepository`; TypeScript: no prefix (`WorkLogRepository` type) | .NET design guidelines, tooling and every library use `I`. TS has no such convention. |
| Member prefix | Avoid `m_` | `_camelCase` private fields in C# | The .NET standard; analyzers expect it. We do not use `m_`, Hungarian or type prefixes anywhere. |
| Enums vs constants | Prefer enums (J3) | Enums for closed sets, `const` for single values | Matches the book. |

(Exceptions versus return codes is covered in `09-clean-code-guidelines.md`.)

## 11. Banned and suspicious names

| Name | Problem | Better |
|---|---|---|
| `data`, `info`, `item`, `obj`, `val`, `temp`, `tmp`, `stuff`, `thing` | Says nothing | The actual concept: `employee`, `workLog` |
| `Manager`, `Helper`, `Utils`, `Common`, `Misc` | A dumping ground | The responsibility: `TimesheetLockPolicy`, `DurationFormatter` |
| `Process`, `Handle`, `Do`, `Run`, `Execute` as a whole method name | No intent | `ApproveTimesheet`, `EscalateAgedBlockers` |
| `flag`, `status` (alone), `type` (alone), `mode` | Ambiguous | `isLocked`, `approvalStatus`, `blockerType` |
| `new`, `old`, `final`, `v2`, `copy` in a name | Hidden history | Fix the code, delete the old one |
| `Impl`, `Base` (without a real hierarchy), `Abstract...` | Encodes structure | A name for what it is |
| `l`, `O`, `I` as variables | Look like 1, 0 | Any real name |
| Abbreviations: `emp`, `mgr`, `proj`, `ts`, `cfg`, `btn`, `usr` | Not searchable, not pronounceable | Full words (allowed: `id`, `url`, `utc`, `dto`, `api`, `ui`, `db`) |
| Negative names: `isNotLocked`, `disableCaching` | Double negatives | `isLocked`, `isCachingEnabled` |

## 12. Enforcement (so it does not depend on memory)

| Where | Tool | Rules |
|---|---|---|
| C# | `.editorconfig` naming rules (IDE1006) as errors | PascalCase types and members, `I` interfaces, `_camelCase` private fields, `Async` suffix, constants PascalCase |
| C# | Roslyn CA1707, CA1720, CA1716, `Meziantou` naming rules | No underscores in identifiers, no type names in identifiers, no reserved words |
| C# | Architecture tests (NetArchTest) | Controllers end with `Controller`, validators with `Validator`, rules with `Rule`, no type named `*Manager`, `*Helper`, `*Util` |
| TypeScript | `@typescript-eslint/naming-convention` | Components, hooks, booleans (`is/has/can/should`), constants, types and enums |
| TypeScript | `unicorn/filename-case`, `unicorn/prevent-abbreviations` (allow-listed), `id-denylist` (`data`, `info`, `temp`, `obj`, `val`, `flag`) | File names and banned or abbreviated identifiers |
| SQL | Migration review checklist plus a test that reads `INFORMATION_SCHEMA` and asserts the names match the patterns in section 6 | Table, column, index and constraint names |
| Docs | `tools/check-doc-names` script in CI | File names are kebab-case, contain no bare codes, and every `features/*.md` is listed in `docs/README.md` |
| Review | PR checklist item: "Could someone new read the names alone and know what this does?" | Final judge |
