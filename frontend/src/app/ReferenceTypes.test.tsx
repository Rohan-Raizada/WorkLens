import { chooseAction } from '@/test/rowMenu';
import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['leavetypes.manage', 'blockertypes.manage'] });

const casual = {
  id: 'l1',
  code: 'CASUAL',
  name: 'Casual',
  behavior: 'Standard',
  requiresApproval: true,
  deductsFromBalance: true,
  allowHalfDay: true,
  allowNegativeBalance: false,
  reasonRequiredAfterDays: null,
  carryForwardDays: 0,
  entitlements: [{ fromYear: 2020, days: 12 }],
  isActive: true,
  version: 'v1',
};

const access = { id: 'b1', code: 'ACCESS', name: 'Access', isActive: true, version: 'v1' };
const environment = { ...access, id: 'b2', code: 'ENV', name: 'Environment' };

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/leave-types': { status: 200, body: [casual] },
    'GET /api/v1/blocker-types': { status: 200, body: [access, environment] },
    ...routes,
  });

describe('leave types', () => {
  it('lists each type with its latest entitlement', async () => {
    api();
    renderAppAt('/admin/leave-types');

    const row = await screen.findByRole('row', { name: /casual/i });
    expect(within(row).getByText('12')).toBeInTheDocument();
  });

  it('creates a leave type', async () => {
    const calls = api({ 'POST /api/v1/leave-types': { status: 201, body: casual } });
    const { user } = renderAppAt('/admin/leave-types');

    await user.click(await screen.findByRole('button', { name: 'New leave type' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText(/^code/i), 'SICK');
    await user.type(within(dialog).getByLabelText(/^name/i), 'Sick');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    expect(calls).toContain('POST /api/v1/leave-types');
  });
});

describe('blocker types', () => {
  it('moves a type up the list', async () => {
    const calls = api({ 'PUT /api/v1/blocker-types/reorder': { status: 200, body: [] } });
    const { user } = renderAppAt('/admin/blocker-types');

    await user.click(await screen.findByRole('button', { name: 'Move Environment up' }));

    expect(calls).toContain('PUT /api/v1/blocker-types/reorder');
  });

  it('asks before deactivating a type', async () => {
    const calls = api({
      'POST /api/v1/blocker-types/b1/deactivate': { status: 200, body: access },
    });
    const { user } = renderAppAt('/admin/blocker-types');

    await chooseAction(user, 'Access', 'Deactivate');
    expect(calls).not.toContain('POST /api/v1/blocker-types/b1/deactivate');
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Deactivate' }),
    );

    expect(calls).toContain('POST /api/v1/blocker-types/b1/deactivate');
  });
});
