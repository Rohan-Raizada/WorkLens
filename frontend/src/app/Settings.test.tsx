import { screen } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['settings.manage'] });

const item = (key: string, value: string): object => ({ key, value, version: '' });

const settings = [
  item('worklog.dailyHourLimit', '24'),
  item('worklog.dailyHourWarning', '10'),
  item('worklog.editWindowDays', '7'),
  item('task.selfAssignEnabled', 'true'),
  item('blocker.escalationWorkingDays', '2'),
  item('security.password.minLength', '12'),
  item('security.password.requireUpper', 'true'),
  item('security.password.requireLower', 'true'),
  item('security.password.requireDigit', 'true'),
  item('security.password.requireSymbol', 'true'),
];

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/settings': { status: 200, body: settings },
    ...routes,
  });

describe('application settings', () => {
  it('shows the values in force', async () => {
    api();
    renderAppAt('/admin/settings');

    expect(await screen.findByLabelText(/^edit window/i)).toHaveValue(7);
  });

  it('refuses the screen without settings.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['categories.manage'] })));
    renderAppAt('/admin/settings');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });

  it('saves only what changed', async () => {
    api({ 'PUT /api/v1/settings': { status: 200, body: settings } });
    const sent = vi.spyOn(globalThis, 'fetch');
    const { user } = renderAppAt('/admin/settings');

    const field = await screen.findByLabelText(/^edit window/i);
    await user.clear(field);
    await user.type(field, '3');
    await user.click(screen.getByRole('button', { name: 'Save all' }));

    const update = sent.mock.calls.find(([, init]) => init?.method === 'PUT');
    expect(update?.[1]?.body).toBe(
      JSON.stringify([{ key: 'worklog.editWindowDays', value: '3', version: '' }]),
    );
  });

  it('CFG-S47: flags a warning above the limit and sends nothing', async () => {
    const calls = api();
    const { user } = renderAppAt('/admin/settings');

    const field = await screen.findByLabelText(/^daily hour warning/i);
    await user.clear(field);
    await user.type(field, '25');

    expect(screen.getByText('Must not be above the daily hour limit.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Save all' })).toBeDisabled();
    expect(calls).not.toContain('PUT /api/v1/settings');
  });

  it('puts the saved values back on discard', async () => {
    api();
    const { user } = renderAppAt('/admin/settings');

    const field = await screen.findByLabelText(/^edit window/i);
    await user.clear(field);
    await user.type(field, '30');
    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(field).toHaveValue(7);
  });
});
