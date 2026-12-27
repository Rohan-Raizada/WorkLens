import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['teams.manage', 'employees.view'] });

const team = {
  id: 't1',
  name: 'Core Platform',
  description: null,
  leadId: null,
  leadName: null,
  isActive: true,
  memberCount: 0,
  version: 'v1',
};

const candidates = [{ id: 'e1', displayName: 'Dev Patel', teamIds: ['t2'], canLead: false }];

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(admin),
    'GET /api/v1/teams?includeInactive=true': { status: 200, body: [team] },
    'GET /api/v1/teams/t1': { status: 200, body: team },
    'GET /api/v1/teams/t1/members': { status: 200, body: [] },
    'GET /api/v1/teams/candidates': { status: 200, body: candidates },
    ...routes,
  });

describe('teams', () => {
  it('EMP-S77: offers a member of another team, who keeps that team', async () => {
    api();
    const { user } = renderAppAt('/teams/t1');

    await user.click(await screen.findByRole('button', { name: 'Add members' }));
    const dialog = await screen.findByRole('dialog');
    await user.click(await within(dialog).findByRole('combobox', { name: /employees/i }));
    await user.click(screen.getByRole('option', { name: 'Dev Patel' }));

    expect(within(dialog).getByText('Dev Patel')).toBeInTheDocument();
    expect(within(dialog).queryByText(/will be moved/)).not.toBeInTheDocument();
  });

  it('EMP-S78: refuses somebody who may not manage teams', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['employees.view'] })));
    renderAppAt('/teams');

    expect(await screen.findByRole('heading', { name: /not allowed|access/i })).toBeInTheDocument();
  });

  it('lists teams with a link to each', async () => {
    api();
    renderAppAt('/teams');

    const link = await screen.findByRole('link', { name: 'Core Platform' });

    expect(link).toHaveAttribute('href', '/teams/t1');
  });
});
