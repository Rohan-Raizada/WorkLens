import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['holidays.manage', 'offices.manage'] });
const year = new Date().getFullYear();

const office = {
  id: 'o1',
  code: 'PUNE',
  name: 'Pune',
  timeZoneId: 'Asia/Kolkata',
  isActive: true,
  staffCount: 3,
  version: 'v1',
};

const holiday = {
  id: 'h1',
  officeId: 'o1',
  date: `${year.toString()}-12-25`,
  name: 'Christmas',
  kind: 'Public',
  version: 'v1',
};

const listKey = (of: number): string => `GET /api/v1/holidays?officeId=o1&year=${of.toString()}`;

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/offices': { status: 200, body: [office] },
    'GET /api/v1/offices/o1/week-offs': { status: 200, body: { sets: [], version: 'v1' } },
    [listKey(year)]: { status: 200, body: [holiday] },
    [listKey(year + 1)]: { status: 200, body: [] },
    ...routes,
  });

describe('holidays', () => {
  it('LVE-S12: reloads for another year and offers copying only when it is empty', async () => {
    const calls = api();
    const { user } = renderAppAt('/admin/holidays');

    await screen.findByRole('cell', { name: 'Christmas' });
    expect(screen.queryByRole('button', { name: /copy from/i })).not.toBeInTheDocument();
    await user.click(screen.getByRole('combobox', { name: /year/i }));
    await user.click(screen.getByRole('option', { name: (year + 1).toString() }));

    expect(
      await screen.findByRole('button', { name: `Copy from ${year.toString()}` }),
    ).toBeInTheDocument();
    expect(calls).toContain(listKey(year + 1));
  });

  it('asks before deleting a holiday', async () => {
    const calls = api({ 'DELETE /api/v1/holidays/h1': { status: 204 } });
    const { user } = renderAppAt('/admin/holidays');

    await user.click(await screen.findByRole('button', { name: 'Delete Christmas' }));
    expect(calls).not.toContain('DELETE /api/v1/holidays/h1');
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Delete' }));

    expect(calls).toContain('DELETE /api/v1/holidays/h1');
  });
});

describe('week-offs', () => {
  it('CFG-S62: previews exactly the second and fourth Saturdays', async () => {
    api();
    const { user } = renderAppAt('/admin/offices');

    await user.click(await screen.findByRole('button', { name: 'Week-offs for Pune' }));
    const dialog = await screen.findByRole('dialog');
    const from = within(dialog).getByLabelText(/effective from/i);
    await user.clear(from);
    await user.type(from, '2027-01-04');
    for (const name of ['Sunday 1st', 'Sunday 2nd', 'Sunday 3rd', 'Sunday 4th', 'Sunday 5th']) {
      await user.click(within(dialog).getByRole('button', { name }));
    }
    for (const name of ['Saturday 1st', 'Saturday 3rd', 'Saturday 5th']) {
      await user.click(within(dialog).getByRole('button', { name }));
    }

    expect(within(dialog).getByTestId('week-off-preview')).toHaveTextContent(
      /^Days off: 2027-01-09, 2027-01-23, 2027-02-13$/,
    );
  });
});
