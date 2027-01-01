// Pure parsing helpers for the scenario traceability check (no file system access, easy to unit test).

export const PENDING_MARKER = 'PENDING';
const SCENARIO_ID = '[A-Z]{3,4}-S\\d+';
const FEATURE_ID = '[A-Z]{3,4}-\\d{2}';

export function parseSpecScenarios(markdown) {
  const scenarios = [];
  let currentFeature = null;
  for (const line of markdown.split('\n')) {
    const header = line.match(new RegExp(`^## (${FEATURE_ID})\\b`));
    if (header) currentFeature = header[1];
    else if (line.startsWith('## Addendum: reporting-line')) currentFeature = 'EMP-04';
    const row = line.match(new RegExp(`^\\| (${SCENARIO_ID}) \\|`));
    if (row) scenarios.push({ id: row[1], feature: currentFeature });
  }
  return scenarios;
}

export function findDuplicateIds(scenarios) {
  const seen = new Set();
  const duplicates = new Set();
  for (const { id } of scenarios) {
    if (seen.has(id)) duplicates.add(id);
    seen.add(id);
  }
  return [...duplicates];
}

const CSHARP_METHOD = /((?:\s*\[[^\]]*\]\s*)+)(?:public|internal)\s+(?:async\s+)?[\w<>[\],\s]+?\s+(\w+)\s*\(/g;

export function scanCSharp(source, file) {
  const found = [];
  const problems = [];
  for (const match of source.matchAll(CSHARP_METHOD)) {
    const attributes = match[1];
    const ids = [...attributes.matchAll(new RegExp(`Trait\\(\\s*"Scenario"\\s*,\\s*"(${SCENARIO_ID})"\\s*\\)`, 'g'))].map((m) => m[1]);
    const skip = attributes.match(/Skip\s*=\s*"([^"]*)"/);
    const pending = skip !== null && skip[1].startsWith(PENDING_MARKER);
    if (skip !== null && !pending) problems.push(`${file}: ${match[2]} is skipped without the ${PENDING_MARKER} marker`);
    for (const id of ids) found.push({ id, file, pending });
  }
  return { found, problems };
}

const TYPESCRIPT_TEST = new RegExp(`\\b(?:it|test)(\\.skip|\\.todo|\\.only)?\\(\\s*(['"\`])(${SCENARIO_ID})\\b([^'"\`]*)`, 'g');
const TYPESCRIPT_FOCUS = /\b(?:it|test|describe)\.only\(|\bf(?:it|describe)\(/;

export function scanTypeScript(source, file) {
  const found = [];
  const problems = [];
  if (TYPESCRIPT_FOCUS.test(source)) problems.push(`${file}: focused test (.only / fit / fdescribe) is not allowed`);
  for (const match of source.matchAll(TYPESCRIPT_TEST)) {
    const modifier = match[1] ?? '';
    const id = match[3];
    const title = match[4];
    const pending = modifier === '.todo' || (modifier === '.skip' && title.includes(PENDING_MARKER));
    if (modifier === '.skip' && !pending) problems.push(`${file}: ${id} is skipped without the ${PENDING_MARKER} marker in its title`);
    found.push({ id, file, pending });
  }
  return { found, problems };
}

export const ScenarioStatus = Object.freeze({ Implemented: 'IMPLEMENTED', Pending: 'PENDING', Missing: 'MISSING' });

export function classifyScenarios(scenarios, testReferences) {
  const byId = new Map();
  for (const ref of testReferences) {
    const list = byId.get(ref.id) ?? [];
    list.push(ref);
    byId.set(ref.id, list);
  }
  return scenarios.map((scenario) => {
    const refs = byId.get(scenario.id) ?? [];
    let status = ScenarioStatus.Missing;
    if (refs.some((r) => !r.pending)) status = ScenarioStatus.Implemented;
    else if (refs.length > 0) status = ScenarioStatus.Pending;
    return { ...scenario, status, files: [...new Set(refs.map((r) => r.file))] };
  });
}

export function findUnknownReferences(scenarios, testReferences) {
  const known = new Set(scenarios.map((s) => s.id));
  return [...new Set(testReferences.filter((r) => !known.has(r.id)).map((r) => `${r.id} (${r.file})`))];
}

export function summarise(classified) {
  const total = classified.length;
  const count = (status) => classified.filter((s) => s.status === status).length;
  return { total, implemented: count(ScenarioStatus.Implemented), pending: count(ScenarioStatus.Pending), missing: count(ScenarioStatus.Missing) };
}
