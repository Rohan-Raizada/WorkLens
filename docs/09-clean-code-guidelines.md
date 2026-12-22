# 09. Clean Code Guidelines

How the lessons of *Clean Code* (Robert C. Martin) become concrete rules in WorkLens. The book is the reference; this document is the project's interpretation, with the tool that enforces each rule wherever one exists. Naming (chapter 2) has its own document: [08-naming-conventions.md](08-naming-conventions.md).

Book smell codes (C, E, F, G, J, N, T) are cited so a reviewer can write "G5" and everyone knows it means duplication.

## 1. Mindset (Chapter 1)

- **Leave the code cleaner than you found it** (the Boy Scout Rule). Every PR may include a small improvement in the code it touches. Large clean-ups go in their own PR so the diff stays reviewable.
- **Bad code costs more every week.** "We will clean it later" is not accepted; later never comes. A change that makes the code worse needs a written reason in the PR.
- **We are authors.** The reader of this code is the next developer, including us in six months. Optimise for reading, since reading outweighs writing by a wide margin.
- **Clean code looks like it was written by someone who cares**: it is small, focused, tested, has no duplication and expresses intent. Each of those is a rule below.

## 2. Functions (Chapter 3)

| Rule from the book | WorkLens rule | Enforced by |
|---|---|---|
| Small; "hardly ever 20 lines" | Target **under 20 lines**, hard limit 30 (analyzer). Indentation depth at most 2 | SonarAnalyzer S138 (length), S3776/CA1502 (complexity under 10) |
| Do one thing | A method that you can describe only with "and" is split. A method that has sections is several methods | Review (G30) |
| One level of abstraction per function; stepdown rule | A public method reads like an outline of private methods, high level first, details below | Review (G34, G6) |
| Few arguments: 0 best, 1 to 2 good, 3 needs justification, more than 3 never | More than 3 parameters is a build warning. Group related parameters into a request object or value object (`DateRange`, not two dates) | S107, F1 |
| No flag arguments | Never pass `bool` to select behaviour. Two methods with clear names: `ApproveTimesheet` and `ReturnTimesheet` | Review (F3); TS rule bans boolean parameters in exported functions |
| No output arguments | No `out`/`ref` for results. Return a value or a `Result<T>` (F2) | CA1021 |
| No side effects; command-query separation | A method either changes state or answers a question. Names state side effects (`GetOrCreate...`) | Review (N7) |
| Prefer exceptions to error codes | See section 6 for how this is applied | |
| Don't repeat yourself | Rule of three: second time note it, third time extract. Duplicated validation or mapping is a defect (G5) | SonarAnalyzer S1192, S4144; jscpd in CI (duplication under 3%) |
| Use descriptive names | A long descriptive name beats a short cryptic one and a comment | `08-naming-conventions.md` |
| Switch statements | Prefer polymorphism (strategies, rule classes) to `switch` on a type or status (G23). A `switch` is allowed once, in a factory | Review |
| Extract try/catch bodies | The body of a `try` is a method call; error handling is a single concern | Review |

Example of the shape we want in `WorkLogService` (names only, not final code):

```
CreateWorkLog(request)
    -> ValidateRequest(request)          // level: orchestration
    -> RunWorkLogRules(context)          // level: orchestration
    -> SaveWorkLog(workLog)              // level: orchestration
    -> QueueNotificationsFor(workLog)    // level: orchestration
```

Each step is its own small method; none contains an `if` that mixes abstraction levels.

## 3. Comments (Chapter 4)

**A comment is a failure to express yourself in code.** First try to make the code say it.

- **Allowed:** legal headers, explanation of *intent* ("why this is deliberately not transactional"), clarification of an unavoidable external format, warnings of consequences ("this job must stay idempotent; it can run twice"), `TODO` with a ticket id, public API XML docs (feed OpenAPI) and amplification of something that looks unimportant but is.
- **Not allowed:** redundant comments that repeat the code, mumbling, journal/change-log comments (Git is the log), attributions and bylines, closing-brace comments, position markers (`// ------`), commented-out code (delete it, Git remembers: C5), HTML in comments, "noise" such as `// default constructor`.
- A comment that is out of date is worse than none (C2). If a comment and the code disagree, the comment is the bug.
- **Replace a comment with a name:** `// check if the week is locked` becomes `if (timesheet.IsLocked)`; a block with an explanatory comment becomes a method named after the comment.

**Enforced by:** `CS1591` only for public API; analyzers for commented-out code (S125); ESLint `no-warning-comments` for TODOs without `(TICKET-123)`.

## 4. Formatting (Chapter 5)

- **The newspaper metaphor:** a file starts with the high-level concept (public members) and detail follows. Callers sit above the methods they call; related methods are close (vertical distance, G10).
- One blank line separates concepts; no blank lines inside a tightly related group.
- Line length target 100, hard limit 120. Declare variables close to first use.
- **Team rules beat personal taste:** the formatter decides, not the author. `.editorconfig` + `dotnet format` for C#, Prettier for TypeScript. Formatting is never discussed in review; the CI check fails instead.
- Files stay small: a C# file is one top-level type; a TypeScript file is one component or one cohesive module. A file over about 300 lines is a signal to split.

## 5. Objects and data structures (Chapter 6)

- **Data/object anti-symmetry:** we deliberately use two kinds of thing.
  - **Objects** hide data and expose behaviour: domain entities (`Timesheet.Submit()`, `WorkLog.EditWithin(window)`). Setters are private; invariants are enforced inside.
  - **Data structures** expose data and have no behaviour: request/response DTOs, query results, report rows. They are immutable records.
  - Do not mix them: no entities in API responses; no business logic in DTOs.
- **Law of Demeter (G36):** a method talks to its own members, its parameters and things it creates, not to the strangers returned by them. No train wrecks such as `task.Project.Owner.Team.Lead.Email`. Ask the object that owns the knowledge (`task.OwnerEmail`) or pass what is needed.
- **Hide the structure:** expose what a caller needs to do (`CanBeCompleted()`), not the fields it must inspect to guess (`Status == X && Blockers.Count == 0`) (G14 feature envy).

## 6. Error handling (Chapter 7)

| Book guidance | WorkLens application |
|---|---|
| Use exceptions rather than return codes | **Exceptions for the unexpected** (database down, bug, broken invariant). **`Result<T>` with a typed `Error` for expected business outcomes** (invalid transition, limit exceeded, not found). This is a deliberate refinement: a `Result` is checked by the compiler and carries a stable error code, so it is not the silent integer code the book warns about. It also keeps ordinary validation failures out of exception handling, which is slow and noisy. |
| Write the `try-catch-finally` first | The global exception handler is written in Phase 0 before any feature; features never catch to hide. |
| Provide context with exceptions | Exceptions carry what failed and with which identifiers (never secrets or personal data). |
| Define exceptions by the caller's needs | One `Error` type with `ErrorType` (Validation, NotFound, Conflict, Forbidden, Unexpected) maps to HTTP in one place. |
| Don't return null | `Get` never returns null; `Find` returns a nullable that the name announces. Collections return empty, never null. Nullable reference types are on, warnings are errors. |
| Don't pass null | Public methods do not accept null; non-nullable types say so. Guard clauses at the boundary only. |
| Define the normal flow | Use the special-case object pattern where it removes `if` ladders (for example a `NoApprover` result instead of null checks). |

## 7. Boundaries (Chapter 8)

Third-party code and the system clock are boundaries. We **wrap them behind our own interfaces** so the rest of the code does not know or care which library is used:

| Boundary | Our interface |
|---|---|
| Time | `IClock` |
| Email | `IEmailSender` |
| Current user and permissions | `ICurrentUser` |
| File/CSV/PDF export | `IReportExporter` |
| Password hashing and tokens | `IPasswordHasher`, `ITokenService` |
| Charts and date pickers in the UI | our shared `BarChart`, `DatePicker` wrap the library |
| HTTP | `apiClient` is the only module that calls `fetch` |

**Learning tests:** when we adopt a library feature we do not know, we write a small test that exercises it as we expect to use it. It documents the behaviour and warns when an upgrade changes it. Keep those tests in a `LearningTests` folder.

## 8. Unit tests (Chapter 9)

| Principle | Rule |
|---|---|
| Three laws of TDD / keep tests clean | Test code gets the same care as production code: naming, small methods, no duplication. Dirty tests get deleted by the team that cannot read them. |
| Test code readability | Build-Operate-Check: builders make the data, one call runs the behaviour, assertions check the result. Domain-specific helper methods in tests are encouraged. |
| One concept per test | One behaviour per test; ideally one assertion, or several assertions about the one outcome. No loops or branching in tests. |
| **F.I.R.S.T.** | **Fast** (the unit suite runs in under 2 minutes), **Independent** (no order dependency, no shared state), **Repeatable** (fake clock, no real network, any machine), **Self-validating** (pass or fail, never "look at the log"), **Timely** (written with or before the code; a PR without tests is not reviewed) |
| T1 insufficient tests / T2 use a coverage tool | Coverage gates in CI (see `05-testing-strategy-and-quality-gates.md`) |
| T3 don't skip trivial tests | They are cheap and document behaviour |
| T4 an ignored test is a question about an ambiguity | A skipped test needs a ticket id and an expiry date; CI fails on a skip older than 14 days |
| T5 test boundary conditions; T6 exhaustively test near bugs | Every limit has a below / at / above test; every bug fix starts with a failing test that reproduces it |
| T7, T8 patterns of failure and coverage are revealing | Review flaky and failing patterns weekly; read the uncovered lines |
| T9 tests should be fast | Slow tests are moved down the pyramid or optimised, never skipped |

## 9. Classes and systems (Chapters 10 and 11)

- **Classes are small, measured by responsibilities, not lines.** Single Responsibility Principle: a class has one reason to change. If its name needs "And" or "Manager", it has several.
- **Cohesion:** methods use the class's fields. A class where each method uses a different subset of the fields is two classes.
- **Organise for change (Open/Closed):** new work-log rules, report types, time strategies and notification channels are added by writing a new class, not by editing a `switch`. This is why the design is made of rule, strategy and exporter interfaces.
- **Dependency Inversion:** high-level policy (the application layer) depends on abstractions it owns; infrastructure implements them. Enforced by architecture tests.
- **Separate construction from use:** objects are created in the composition root (`Program.cs`, `AddXxxModule()`), never with `new` inside business code. No static service locators. (G18: static only for pure functions.)
- **Cross-cutting concerns** (authorisation, logging, auditing, validation, transactions) are applied once, in the pipeline, through attributes, filters, interceptors and middleware, not repeated in every method.
- **Simple design, in order (Kent Beck's rules, chapter 12):** runs all the tests; no duplication; expresses intent; minimises the number of classes and methods. Do not add abstractions "in case"; add them on the second real use.

## 10. Concurrency (Chapter 13) and emergence

- Keep concurrent code separate and minimal. Our concurrency is: web requests (stateless handlers), background jobs (one instance at a time, guarded by a lock), and database writes (optimistic concurrency with `rowversion`).
- Services are stateless; no mutable static state; shared data is limited, copied or immutable.
- Jobs are idempotent: running one twice produces the same result (the outbox and the event-attendance logs rely on it).

## 11. Successive refinement and refactoring (Chapter 14)

- Write it, make it work, then make it clean, in small steps with the tests green after each step. The first draft is never the deliverable.
- Never refactor without tests around the code. If there are none, add characterisation tests first.
- No "big rewrite". The Boy Scout Rule delivers improvement continuously.

## 12. Smells and heuristics checklist (Chapter 17)

Use this in code review and self-review. A comment of the form `G5` in a PR is enough.

| Group | Codes (what to look for) |
|---|---|
| **Comments** | C1 information that belongs elsewhere (Git, tracker) · C2 obsolete · C3 redundant · C4 poorly written · C5 commented-out code |
| **Environment** | E1 build needs more than one step · E2 tests need more than one step (we require one command each: `./build` and `./test`) |
| **Functions** | F1 too many arguments · F2 output arguments · F3 flag arguments · F4 dead function |
| **General** | G1 several languages in one file · G2 obvious behaviour unimplemented · G3 wrong behaviour at the boundaries · G4 overridden safeties (disabled warnings, `#pragma`, `eslint-disable`) · **G5 duplication** · G6 code at the wrong level of abstraction · G7 base class depends on derived classes · G8 too much information (large public surface) · G9 dead code · G10 vertical separation · **G11 inconsistency** · G12 clutter (unused variables, empty constructors) · G13 artificial coupling · G14 feature envy · G15 selector arguments · **G16 obscured intent** · G17 misplaced responsibility · G18 inappropriate static · G19 use explanatory variables · G20 function names say what they do · G21 understand the algorithm · G22 make logical dependencies physical · G23 prefer polymorphism to if/else and switch · G24 follow standard conventions · **G25 replace magic numbers with named constants** · G26 be precise (no ignored null, rounding, concurrency) · G27 structure over convention · G28 encapsulate conditionals · G29 avoid negative conditionals · G30 functions do one thing · G31 hidden temporal coupling · G32 don't be arbitrary · G33 encapsulate boundary conditions · G34 one level of abstraction descent · G35 keep configurable data at high levels · G36 avoid transitive navigation |
| **Java (here: C#/TS)** | J1 import lists (use organised usings/imports) · J2 don't inherit constants · **J3 constants versus enums: use enums** |
| **Names** | N1 descriptive · N2 right level of abstraction · N3 standard nomenclature · N4 unambiguous · N5 long names for long scopes · N6 no encodings · N7 names describe side effects |
| **Tests** | T1 to T9 as in section 8 |

### Rules we treat as non-negotiable (a PR fails on these)

1. **G25 / J3:** no magic numbers or strings; enums and constants (see `02-coding-standards-and-tooling.md` section 1).
2. **G5:** no copy-paste logic; a shared concept lives in one place.
3. **G4:** no suppression (`#pragma warning disable`, `// eslint-disable`, `[SuppressMessage]`) without a comment giving the reason and a ticket.
4. **C5 / G9:** no commented-out code and no dead code.
5. **F3:** no boolean flag arguments in new code.
6. **G11:** the glossary terms are used consistently everywhere.
7. **T1:** every scenario in the feature spec has a test (see traceability).

## 13. Reviewing against this document

A pull request is approved when the reviewer can answer yes to all of:

1. Can I understand each function without reading its callees? (functions, abstraction levels)
2. Do the names tell me what things are for, and do they match the glossary? (naming)
3. Is each class responsible for one thing, and could I add a similar behaviour without editing it? (SRP, OCP)
4. Is there any duplication, magic value or suppressed warning? (G5, G25, G4)
5. Are failure paths explicit and tested, with no null handed around? (error handling)
6. Do the tests read as documentation, run fast and cover the scenarios and boundaries? (F.I.R.S.T., T1 to T9)
7. Is the code in the area I touched as clean as or cleaner than before? (Boy Scout Rule)
