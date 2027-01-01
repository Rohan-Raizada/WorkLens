import { isAllowed } from '@/features/auth/access';

describe('isAllowed', () => {
  const held = ['reports.view.team'];

  it('AUTH-S79: grants "any" with one code held and denies "all" with one missing', () => {
    expect(isAllowed(held, { any: ['reports.view.team', 'reports.view.all'] })).toBe(true);
    expect(isAllowed(held, { all: ['reports.view.team', 'reports.export'] })).toBe(false);
  });
});
