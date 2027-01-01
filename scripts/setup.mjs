// One-time per clone: point git at the committed hooks and make them executable.
import { spawnSync } from 'node:child_process';
import { chmodSync, readdirSync } from 'node:fs';

const run = (cmd, args) => spawnSync(cmd, args, { stdio: 'inherit' });

run('git', ['config', 'core.hooksPath', '.githooks']);
for (const file of readdirSync('.githooks')) {
  try { chmodSync(`.githooks/${file}`, 0o755); } catch { /* not supported on this filesystem */ }
}
console.log('Git hooks installed (core.hooksPath=.githooks).');
console.log('Run `npm run verify` any time to run the commit checks by hand.');
