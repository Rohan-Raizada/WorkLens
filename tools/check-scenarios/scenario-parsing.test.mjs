import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  ScenarioStatus, classifyScenarios, findDuplicateIds, findUnknownReferences,
  parseSpecScenarios, scanCSharp, scanTypeScript, summarise,
} from './scenario-parsing.mjs';

const SPEC = `
## TSK-05 Transitions
| ID | Given | Layer |
| TSK-S73 | Given IN_PROGRESS, then ok | Unit |
| TSK-S74 | Given IN_REVIEW, then ok | Integration |
## Addendum: reporting-line history
| EMP-S141 | Given a manager | Integration |
`;

test('parseSpecScenarios assigns each scenario to the preceding feature header', () => {
  const result = parseSpecScenarios(SPEC);
  assert.deepEqual(result, [
    { id: 'TSK-S73', feature: 'TSK-05' }, { id: 'TSK-S74', feature: 'TSK-05' }, { id: 'EMP-S141', feature: 'EMP-04' },
  ]);
});

test('findDuplicateIds reports repeated scenario ids', () => {
  assert.deepEqual(findDuplicateIds([{ id: 'A-S1' }, { id: 'B-S1' }, { id: 'A-S1' }]), ['A-S1']);
});

test('scanCSharp reads trait ids and treats Skip = PENDING as pending', () => {
  const source = `
    [Fact]
    [Trait("Scenario", "TSK-S73")]
    public void Move_FromInProgressToCompleted_Succeeds() { }

    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "TSK-S74")]
    public async Task Move_FromReview_Succeeds() { }
  `;
  const { found, problems } = scanCSharp(source, 'T.cs');
  assert.deepEqual(found, [{ id: 'TSK-S73', file: 'T.cs', pending: false }, { id: 'TSK-S74', file: 'T.cs', pending: true }]);
  assert.deepEqual(problems, []);
});

test('scanCSharp flags a skip without the PENDING marker', () => {
  const source = `[Fact(Skip = "flaky")]\n[Trait("Scenario", "TSK-S73")]\npublic void Something_Fails() { }`;
  assert.equal(scanCSharp(source, 'T.cs').problems.length, 1);
});

test('scanTypeScript reads ids from titles and handles todo, skip and only', () => {
  const source = `
    it('TSK-S73: completes directly', () => {});
    it.todo('TSK-S74: pending one');
    it.skip('TSK-S75: waiting PENDING', () => {});
  `;
  const { found, problems } = scanTypeScript(source, 'a.test.ts');
  assert.deepEqual(found.map((f) => [f.id, f.pending]), [['TSK-S73', false], ['TSK-S74', true], ['TSK-S75', true]]);
  assert.deepEqual(problems, []);
  assert.equal(scanTypeScript(`it.only('TSK-S73: x', () => {});`, 'a.test.ts').problems.length, 1);
  assert.equal(scanTypeScript(`it.skip('TSK-S73: no marker', () => {});`, 'a.test.ts').problems.length, 1);
});

test('classifyScenarios distinguishes implemented, pending and missing', () => {
  const scenarios = [{ id: 'A-S1' }, { id: 'A-S2' }, { id: 'A-S3' }];
  const refs = [{ id: 'A-S1', file: 'x', pending: false }, { id: 'A-S2', file: 'y', pending: true }];
  const result = classifyScenarios(scenarios, refs);
  assert.deepEqual(result.map((s) => s.status), [ScenarioStatus.Implemented, ScenarioStatus.Pending, ScenarioStatus.Missing]);
  assert.deepEqual(summarise(result), { total: 3, implemented: 1, pending: 1, missing: 1 });
});

test('findUnknownReferences lists ids not present in the specs', () => {
  assert.deepEqual(findUnknownReferences([{ id: 'A-S1' }], [{ id: 'A-S9', file: 'f' }]), ['A-S9 (f)']);
});
