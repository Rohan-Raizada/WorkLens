// Conventional Commits check used by the commit-msg hook and by CI on PR titles.
import { readFileSync } from 'node:fs';

export const COMMIT_TYPES = ['feat', 'fix', 'test', 'refactor', 'docs', 'chore', 'build', 'ci', 'perf', 'revert'];
const SUBJECT_MAX_LENGTH = 72;
const PATTERN = new RegExp(`^(${COMMIT_TYPES.join('|')})(\\([a-z0-9-]+(, ?[a-z0-9-]+)*\\))?!?: .+`);
const IGNORED = /^(Merge |Revert "|fixup! |squash! )/;

export function validateCommitMessage(message) {
  const subject = message.split('\n')[0].trim();
  if (IGNORED.test(subject)) return [];
  const problems = [];
  if (!PATTERN.test(subject)) {
    problems.push(`Subject must look like "type(scope): description". Types: ${COMMIT_TYPES.join(', ')}.`);
  }
  if (subject.length > SUBJECT_MAX_LENGTH) {
    problems.push(`Subject is ${subject.length} characters; the limit is ${SUBJECT_MAX_LENGTH}.`);
  }
  if (/\.$/.test(subject)) problems.push('Subject must not end with a full stop.');
  return problems;
}

if (process.argv[1] && process.argv[1].endsWith('check-commit-msg.mjs') && process.argv[2]) {
  const problems = validateCommitMessage(readFileSync(process.argv[2], 'utf8'));
  if (problems.length > 0) {
    console.error('\nCommit message rejected:');
    problems.forEach((p) => console.error(`  - ${p}`));
    console.error('Example: feat(tasks): TSK-05 enforce transition rules\n');
    process.exit(1);
  }
}
