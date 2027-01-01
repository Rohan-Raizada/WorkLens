import { chooseAction } from '@/test/rowMenu';
import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['activitytypes.manage'] });

const townHall = {
  id: 'a1',
  code: 'TOWN_HALL',
  name: 'Town hall',
  bucket: 'CompanyActivity',
  defaultWorkCategoryId: null,
  countsAsWork: true,
  mandatory: false,
  nonBillable: true,
  defaultDurationMinutes: 60,
  isActive: true,
  version: 'v1',
};

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/activity-types': { status: 200, body: [townHall] },
    'GET /api/v1/categories': { status: 200, body: [] },
    ...routes,
  });

describe('activity types', () => {
  it('lists types with their bucket', async () => {
    api();
    renderAppAt('/admin/activity-types');

    const row = await screen.findByRole('row', { name: /TOWN_HALL/ });
    expect(within(row).getByText('Company activity')).toBeInTheDocument();
  });

  it('refuses the screen without activitytypes.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['categories.manage'] })));
    renderAppAt('/admin/activity-types');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });

  it('creates a type', async () => {
    const calls = api({ 'POST /api/v1/activity-types': { status: 201, body: townHall } });
    const { user } = renderAppAt('/admin/activity-types');

    await user.click(await screen.findByRole('button', { name: 'New activity type' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText(/^code/i), 'HACKATHON');
    await user.type(within(dialog).getByLabelText(/^name/i), 'Hackathon');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    expect(calls).toContain('POST /api/v1/activity-types');
  });

  it('keeps mandatory off for time that does not count as work', async () => {
    api();
    const { user } = renderAppAt('/admin/activity-types');

    await user.click(await screen.findByRole('button', { name: 'New activity type' }));
    const dialog = screen.getByRole('dialog');
    await user.click(within(dialog).getByRole('switch', { name: 'Counts as work' }));

    expect(within(dialog).getByRole('switch', { name: 'Mandatory' })).toBeDisabled();
  });

  it('asks before deactivating a type', async () => {
    const calls = api({
      'POST /api/v1/activity-types/a1/deactivate': { status: 200, body: townHall },
    });
    const { user } = renderAppAt('/admin/activity-types');

    await chooseAction(user, 'Town hall', 'Deactivate');
    expect(calls).not.toContain('POST /api/v1/activity-types/a1/deactivate');
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Deactivate' }),
    );

    expect(calls).toContain('POST /api/v1/activity-types/a1/deactivate');
  });
});
