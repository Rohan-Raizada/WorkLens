import { safeReturnUrl } from '@/features/auth/safeReturnUrl';

describe('safeReturnUrl', () => {
  it.each(['//evil.com', 'https://evil.com', '/\\evil.com', 'tasks', '/not-a-route', null])(
    'AUTH-S10: sends %s to the home page instead',
    (returnUrl) => {
      expect(safeReturnUrl(returnUrl)).toBe('/');
    },
  );

  it('keeps a registered route with its query', () => {
    expect(safeReturnUrl('/tasks?status=TODO')).toBe('/tasks?status=TODO');
  });
});
