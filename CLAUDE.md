# WorkLens: guidance for Claude Code

Read `docs/10-engineering-rules.md` before any change. Key points:

- Spec first, tests first: for each feature, write all scenario tests as `PENDING` first, then implement one scenario at a time.
- Scenario IDs (for example `TSK-S73`) go in `[Trait("Scenario","...")]` (C#) or the start of the test title (TypeScript).
- Run `npm run verify` before proposing a commit; never use `--no-verify`; do not commit or push unless asked.
- Naming and Clean Code rules: `docs/08-naming-conventions.md`, `docs/09-clean-code-guidelines.md`. Standards: `docs/02-coding-standards-and-tooling.md`. Tests: `docs/05-testing-strategy-and-quality-gates.md`.
- Feature specs: `docs/features/`. Decisions: `docs/07-decisions-and-open-questions.md` (wins over the catalog).
- Branching: `main` is release-ready; `dev` is the integration branch. Branch features from latest `dev` and open PRs into `dev`; promote `dev` to `main` via PR.
