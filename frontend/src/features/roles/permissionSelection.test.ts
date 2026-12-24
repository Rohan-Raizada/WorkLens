import { neededBy, togglePermission } from '@/features/roles/permissionSelection';

const catalog = [
  { code: 'tasks.view', description: 'View tasks', requires: [] },
  { code: 'tasks.manage', description: 'Manage tasks', requires: ['tasks.view'] },
];

describe('permission selection', () => {
  it('EMP-S117: ticking a permission also ticks the one it needs', () => {
    expect(togglePermission([], 'tasks.manage', catalog)).toEqual(['tasks.manage', 'tasks.view']);
  });

  it('EMP-S117: a needed permission cannot be unticked while another relies on it', () => {
    const selected = ['tasks.manage', 'tasks.view'];

    expect(neededBy('tasks.view', selected, catalog)).toEqual(['tasks.manage']);
    expect(togglePermission(selected, 'tasks.view', catalog)).toEqual(selected);
  });

  it('unticks a permission nothing relies on', () => {
    const left = togglePermission(['tasks.manage', 'tasks.view'], 'tasks.manage', catalog);

    expect(left).toEqual(['tasks.view']);
  });
});
