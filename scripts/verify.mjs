// The single entry point for "is this safe to commit / push". Used by the git hooks, by hand and by CI.
//   node scripts/verify.mjs --stage=pre-commit [--all]   fast checks on staged files (or everything with --all)
//   node scripts/verify.mjs --stage=pre-push             full checks, same as CI
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';

const args = process.argv.slice(2);
const stage = (args.find((a) => a.startsWith('--stage=')) ?? '--stage=pre-commit').split('=')[1];
const checkAll = args.includes('--all') || stage !== 'pre-commit';
const IS_FULL = stage !== 'pre-commit';

const FORBIDDEN_FILE = /(^|\/)(\.env(\..+)?|.*\.pfx|.*\.snk|.*\.key|secrets\.json|appsettings\..+\.local\.json|id_rsa.*|.*\.pem)$/i;
const ALLOWED_FILE = /\.env\.example$/i;
const SECRET_CONTENT = /(AKIA[0-9A-Z]{16}|-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----|(password|secret|apikey|api_key|connectionstring)\s*[:=]\s*["'][^"'\s]{12,}["'])/i;
const PROTECTED_BRANCHES = ['main', 'master', 'dev'];

const results = [];

function sh(command, options = {}) {
  return spawnSync(command, { shell: true, encoding: 'utf8', stdio: options.capture ? 'pipe' : 'inherit', cwd: options.cwd });
}
function capture(command) {
  const r = sh(command, { capture: true });
  return r.status === 0 ? r.stdout.trim() : '';
}

function step(name, fn) {
  const started = Date.now();
  process.stdout.write(`\n==> ${name}\n`);
  const ok = fn();
  const seconds = ((Date.now() - started) / 1000).toFixed(1);
  results.push({ name, ok, seconds });
  if (!ok) {
    console.error(`\nFAILED: ${name} (${seconds}s)`);
    summary();
    process.exit(1);
  }
}

function summary() {
  console.log('\n--- verify summary ---');
  results.forEach((r) => console.log(`${r.ok ? 'PASS' : 'FAIL'}  ${r.name} (${r.seconds}s)`));
}

const staged = checkAll
  ? capture('git ls-files').split('\n').filter(Boolean)
  : capture('git diff --cached --name-only --diff-filter=ACMR').split('\n').filter(Boolean);
const touches = (pattern) => staged.some((f) => pattern.test(f));

const hasBackend = existsSync('backend/WorkLens.sln');
const hasFrontend = existsSync('frontend/package.json') && existsSync('frontend/node_modules');
const backendChanged = hasBackend && (checkAll || touches(/^backend\//) || touches(/^(Directory\.|global\.json|\.editorconfig)/));
const frontendChanged = hasFrontend && (checkAll || touches(/^frontend\//) || touches(/^\.editorconfig/));
const frontendNeedsInstall = existsSync('frontend/package.json') && !existsSync('frontend/node_modules');

console.log(`verify: stage=${stage} files=${staged.length} backend=${backendChanged} frontend=${frontendChanged}`);

if (stage === 'pre-push' && !process.env.CI) {
  step('Not pushing directly to a protected branch', () => {
    const branch = capture('git branch --show-current');
    if (PROTECTED_BRANCHES.includes(branch)) { console.error(`Direct pushes from "${branch}" are not allowed. Use a feature branch and a PR.`); return false; }
    return true;
  });
}

step('No secrets or forbidden files', () => {
  let ok = true;
  for (const file of staged) {
    if (FORBIDDEN_FILE.test(file) && !ALLOWED_FILE.test(file)) { console.error(`Forbidden file: ${file}`); ok = false; continue; }
    if (!existsSync(file) || !/\.(cs|ts|tsx|js|mjs|json|ya?ml|config|md|ps1|sh|env)$/i.test(file) || /(^|\/)(package-lock|docs\/)/.test(file)) continue;
    if (SECRET_CONTENT.test(readFileSync(file, 'utf8'))) { console.error(`Possible secret in: ${file}`); ok = false; }
  }
  return ok;
});

step('Repository tooling tests', () => sh('node --test tools/check-scenarios/scenario-parsing.test.mjs').status === 0);
step(IS_FULL ? 'Scenario traceability (strict: done features complete)' : 'Scenario traceability (spec mode)',
  () => sh(`node tools/check-scenarios/check-scenarios.mjs${IS_FULL ? ' --strict' : ''}`).status === 0);

if (frontendNeedsInstall && (checkAll || touches(/^frontend\//))) {
  step('Frontend dependencies installed', () => { console.error('Run: npm --prefix frontend install'); return false; });
}

if (backendChanged) {
  const configuration = IS_FULL ? 'Release' : 'Debug';
  step('Backend restore', () => sh('dotnet restore backend/WorkLens.sln --verbosity quiet').status === 0);
  step('Backend format check', () => sh('dotnet format backend/WorkLens.sln --verify-no-changes --no-restore --verbosity minimal').status === 0);
  step(`Backend build (${configuration}, warnings are errors)`, () => sh(`dotnet build backend/WorkLens.sln -c ${configuration} --no-restore -warnaserror --verbosity quiet`).status === 0);
  step('Backend tests', () => {
    const filter = IS_FULL ? '' : ' --filter "Category!=Integration"';
    return sh(`dotnet test backend/WorkLens.sln -c ${configuration} --no-build --verbosity minimal${filter}`).status === 0;
  });
  if (IS_FULL) step('Backend dependency audit', () => {
    const out = capture('dotnet list backend/WorkLens.sln package --vulnerable --include-transitive');
    if (/has the following vulnerable packages/.test(out) && /(High|Critical)/.test(out)) { console.error(out); return false; }
    return true;
  });
}

if (frontendChanged) {
  const npm = 'npm --prefix frontend run --silent';
  step('Frontend format check', () => sh(`${npm} format:check`).status === 0);
  step('Frontend lint (zero warnings)', () => sh(`${npm} lint`).status === 0);
  step('Frontend typecheck', () => sh(`${npm} typecheck`).status === 0);
  step('Frontend tests', () => sh(`${npm} test`).status === 0);
  if (IS_FULL) {
    step('Frontend production build', () => sh(`${npm} build`).status === 0);
    step('Frontend dependency audit', () => sh('npm --prefix frontend audit --audit-level=high').status === 0);
  }
}

summary();
console.log('\nAll checks passed.');
