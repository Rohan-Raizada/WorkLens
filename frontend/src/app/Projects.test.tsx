import { chooseAction } from '@/test/rowMenu';
import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const manager = aUser({
  permissions: ['projects.view', 'projects.manage', 'projects.members.manage'],
});

const row = {
  id: 'p1',
  code: 'BILL',
  name: 'Billing Revamp',
  type: 'Internal',
  status: 'Planned',
  ownerName: 'Meera Nair',
  memberCount: 2,
  estimatedHours: 40,
};

const detail = {
  ...row,
  description: null,
  ownerId: '1',
  startDate: '2026-01-05',
  endDate: null,
  canEdit: true,
  canManageMembers: true,
  allowedStatuses: ['OnHold', 'Completed'],
  canUnarchive: false,
  version: 'v1',
};

const members = [
  { employeeId: '1', name: 'Meera Nair', isOwner: true, joinedOn: '2026-01-05' },
  { employeeId: '2', name: 'Asha Rao', isOwner: false, joinedOn: '2026-01-06' },
];

const api = (routes: FakeRoutes = {}, user = manager): string[] =>
  fakeApi({
    ...sessionOf(user),
    'GET /api/v1/projects?page=1&pageSize=25&q=': {
      status: 200,
      body: { items: [row], totalCount: 1 },
    },
    'GET /api/v1/projects/p1': { status: 200, body: detail },
    'GET /api/v1/projects/p1/members': { status: 200, body: members },
    'GET /api/v1/projects/p1/status-history': { status: 200, body: [] },
    'GET /api/v1/projects/people': {
      status: 200,
      body: [{ id: '3', name: 'Ravi Kumar', canOwn: false }],
    },
    ...routes,
  });

describe('projects', () => {
  it('lists projects with a link to each', async () => {
    api();
    renderAppAt('/projects');

    expect(await screen.findByRole('link', { name: 'Billing Revamp' })).toHaveAttribute(
      'href',
      '/projects/p1',
    );
  });

  it('PRJ-S11: offers no new project button to someone who cannot manage', async () => {
    api({}, aUser({ permissions: ['projects.view'] }));
    renderAppAt('/projects');

    await screen.findByRole('link', { name: 'Billing Revamp' });
    expect(screen.queryByRole('button', { name: 'New project' })).not.toBeInTheDocument();
  });

  it('creates a project', async () => {
    const calls = api({ 'POST /api/v1/projects': { status: 201, body: detail } });
    const { user } = renderAppAt('/projects');

    await user.click(await screen.findByRole('button', { name: 'New project' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText(/^name/i), 'Billing Revamp');
    await user.type(within(dialog).getByLabelText(/^code/i), 'BILL');
    await user.type(within(dialog).getByLabelText(/^start date/i), '2026-01-05');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    expect(calls).toContain('POST /api/v1/projects');
  });

  it('adds a member', async () => {
    const calls = api({ 'POST /api/v1/projects/p1/members': { status: 204 } });
    const { user } = renderAppAt('/projects/p1');

    await user.click(await screen.findByRole('button', { name: 'Add members' }));
    const dialog = screen.getByRole('dialog');
    await user.click(await within(dialog).findByRole('checkbox', { name: 'Ravi Kumar' }));
    await user.click(within(dialog).getByRole('button', { name: 'Add' }));

    expect(calls).toContain('POST /api/v1/projects/p1/members');
  });

  it('asks before removing a member', async () => {
    const calls = api({ 'DELETE /api/v1/projects/p1/members/2': { status: 204 } });
    const { user } = renderAppAt('/projects/p1');

    await chooseAction(user, 'Asha Rao', 'Remove');
    expect(calls).not.toContain('DELETE /api/v1/projects/p1/members/2');
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Remove' }));

    expect(calls).toContain('DELETE /api/v1/projects/p1/members/2');
  });

  it('PRJ-S45: shows a developer the members without any controls', async () => {
    api(
      {
        'GET /api/v1/projects/p1': {
          status: 200,
          body: { ...detail, canEdit: false, canManageMembers: false },
        },
      },
      aUser({ permissions: ['projects.view'] }),
    );
    renderAppAt('/projects/p1');

    expect(await screen.findByText('Asha Rao')).toBeInTheDocument();
    for (const name of ['Edit', 'Add members', 'Remove Asha Rao']) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument();
    }
  });

  it('PRJ-S61: offers only the statuses an active project may move to', async () => {
    const calls = api({ 'POST /api/v1/projects/p1/status': { status: 204 } });
    const { user } = renderAppAt('/projects/p1');

    await user.click(await screen.findByRole('button', { name: 'Change status' }));
    const offered = screen.getAllByRole('menuitem').map((item) => item.textContent);
    expect(offered).toEqual(['Put on hold', 'Complete']);
    await user.click(screen.getByRole('menuitem', { name: 'Put on hold' }));
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Put on hold' }),
    );

    expect(calls).toContain('POST /api/v1/projects/p1/status');
  });

  it('asks for a reason before reopening a completed project', async () => {
    api({
      'GET /api/v1/projects/p1': {
        status: 200,
        body: { ...detail, status: 'Completed', allowedStatuses: ['Active', 'Archived'] },
      },
    });
    const { user } = renderAppAt('/projects/p1');

    await user.click(await screen.findByRole('button', { name: 'Change status' }));
    await user.click(screen.getByRole('menuitem', { name: 'Reopen' }));
    const dialog = screen.getByRole('dialog');
    const confirm = within(dialog).getByRole('button', { name: 'Reopen' });
    expect(confirm).toBeDisabled();
    await user.type(within(dialog).getByLabelText(/^reason/i), 'More work came in');

    expect(confirm).toBeEnabled();
  });

  it('includes archived projects when asked', async () => {
    const calls = api({
      'GET /api/v1/projects?page=1&pageSize=25&q=&showArchived=true': {
        status: 200,
        body: { items: [], totalCount: 0 },
      },
    });
    const { user } = renderAppAt('/projects');

    await user.click(await screen.findByRole('checkbox', { name: 'Show archived' }));

    expect(calls).toContain('GET /api/v1/projects?page=1&pageSize=25&q=&showArchived=true');
  });
});
