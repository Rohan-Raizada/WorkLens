// Scenario traceability: every scenario in docs/features must be traceable to a test.
// Modes:
//   (default)          spec mode: no duplicate or unknown IDs, no stray skips or focused tests
//   --strict           also: every feature listed in done-features.json is fully IMPLEMENTED
//   --feature <ID>     report one feature and fail unless all its scenarios are IMPLEMENTED
//   --matrix           print the scenario -> status -> files matrix as CSV
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  ScenarioStatus, classifyScenarios, findDuplicateIds, findUnknownReferences,
  parseSpecScenarios, scanCSharp, scanTypeScript, summarise,
} from './scenario-parsing.mjs';

const ROOT = resolve(fileURLToPath(import.meta.url), '..', '..', '..');
const SPEC_DIR = join(ROOT, 'docs', 'features');
const TEST_ROOTS = [join(ROOT, 'backend', 'tests'), join(ROOT, 'frontend', 'src'), join(ROOT, 'frontend', 'e2e')];
const DONE_FILE = join(ROOT, 'tools', 'check-scenarios', 'done-features.json');
const IGNORED_DIRECTORIES = new Set(['node_modules', 'bin', 'obj', 'dist', 'coverage']);

function walk(directory) {
  if (!existsSync(directory)) return [];
  return readdirSync(directory).flatMap((name) => {
    if (IGNORED_DIRECTORIES.has(name)) return [];
    const path = join(directory, name);
    return statSync(path).isDirectory() ? walk(path) : [path];
  });
}

function loadScenarios() {
  return readdirSync(SPEC_DIR).filter((f) => f.endsWith('.md'))
    .flatMap((f) => parseSpecScenarios(readFileSync(join(SPEC_DIR, f), 'utf8')));
}

function scanTests() {
  const references = [];
  const problems = [];
  for (const file of TEST_ROOTS.flatMap(walk)) {
    const shown = relative(ROOT, file).replaceAll('\\', '/');
    let result = null;
    if (/Tests?\.cs$/.test(file) || /[\\/]tests[\\/].+\.cs$/.test(file)) result = scanCSharp(readFileSync(file, 'utf8'), shown);
    else if (/\.(test|spec)\.(ts|tsx)$/.test(file)) result = scanTypeScript(readFileSync(file, 'utf8'), shown);
    if (result) { references.push(...result.found); problems.push(...result.problems); }
  }
  return { references, problems };
}

function readDoneFeatures() {
  if (!existsSync(DONE_FILE)) return [];
  const listed = JSON.parse(readFileSync(DONE_FILE, 'utf8')).fullyTestedFeatures;
  // A renamed or missing key must fail, not silently check nothing.
  if (!Array.isArray(listed)) throw new Error('done-features.json needs a "fullyTestedFeatures" list');
  return listed.map((feature) => feature.id);
}

function printSummary(label, summary) {
  console.log(`${label}: ${summary.total} scenarios | ${summary.implemented} implemented | ${summary.pending} pending | ${summary.missing} missing`);
}

function main() {
  const args = process.argv.slice(2);
  const strict = args.includes('--strict');
  const featureIndex = args.indexOf('--feature');
  const feature = featureIndex >= 0 ? args[featureIndex + 1] : null;
  const failures = [];

  const scenarios = loadScenarios();
  const { references, problems } = scanTests();
  failures.push(...problems);
  findDuplicateIds(scenarios).forEach((id) => failures.push(`Duplicate scenario ID in the specs: ${id}`));
  findUnknownReferences(scenarios, references).forEach((ref) => failures.push(`Test references an unknown scenario: ${ref}`));

  const classified = classifyScenarios(scenarios, references);
  if (args.includes('--matrix')) {
    console.log('scenario,feature,status,files');
    classified.forEach((s) => console.log(`${s.id},${s.feature},${s.status},"${s.files.join(';')}"`));
    return;
  }

  printSummary('All specs', summarise(classified));
  const mustBeComplete = feature ? [feature] : strict ? readDoneFeatures() : [];
  for (const id of mustBeComplete) {
    const own = classified.filter((s) => s.feature === id);
    if (own.length === 0) { failures.push(`Feature ${id} has no scenarios in the specs`); continue; }
    printSummary(`Feature ${id}`, summarise(own));
    own.filter((s) => s.status !== ScenarioStatus.Implemented)
      .forEach((s) => failures.push(`${id}: scenario ${s.id} is ${s.status}`));
  }

  if (failures.length > 0) {
    console.error(`\nScenario check failed (${failures.length}):`);
    failures.slice(0, 40).forEach((f) => console.error(`  - ${f}`));
    if (failures.length > 40) console.error(`  ... and ${failures.length - 40} more`);
    process.exit(1);
  }
  console.log('Scenario check passed.');
}

main();
