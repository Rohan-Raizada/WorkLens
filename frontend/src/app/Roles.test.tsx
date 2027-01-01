import { chooseAction } from '@/test/rowMenu';
import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const manager = aUser({ permissions: ['roles.manage', 'tasks.view'] });

const summary = (id: string, name: string, isSystem = false): Record<string, unknown> => ({
  id,
  name,
  isSystem,
  code: id,
  description: '',
  permissionCount: 1,
  employeeCount: 0,
});

const detail = (employeeCount: number): Record<string, unknown> => ({
  ...summary('r1', 'Team Lead'),
  employeeCount,
  permissionCodes: ['tasks.view'],
  version: 'v1',
});

const catalog = [
  {
    module: 'Tasks',
    permissions: [
      { code: 'tasks.view', description: 'View tasks within scope.', requires: [] },
      { code: 'audit.view', description: 'View the audit log.', requires: [] },
    ],
  },
];

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(manager),
    'GET /api/v1/permissions': { status: 200, body: catalog },
    'GET /api/v1/roles': {
      status: 200,
      body: [summary('s', 'System Administrator', true), summary('r1', 'Team Lead')],
    },
    'GET /api/v1/roles/r1': { status: 200, body: detail(6) },
    ...routes,
  });

const box = (name: string): HTMLElement => screen.getByRole('checkbox', { name: new RegExp(name) });

describe('roles list', () => {
  it('lists roles and offers no delete for the protected one', async () => {
    api();
    const { user } = renderAppAt('/admin/roles');

    const system = await screen.findByRole('row', { name: /System Administrator/ });
    await user.click(within(system).getByRole('button', { name: /Actions for/ }));
    expect(screen.queryByRole('menuitem', { name: 'Delete' })).not.toBeInTheDocument();
    await user.keyboard('{Escape}');
    await user.click(screen.getByRole('button', { name: 'Actions for Team Lead' }));
    expect(screen.getByRole('menuitem', { name: 'Delete' })).toBeInTheDocument();
  });

  it('EMP-S125: explains why a role in use cannot be deleted', async () => {
    api({ 'DELETE /api/v1/roles/r1': { status: 409, body: { errorCode: 'ROLE_IN_USE' } } });
    const { user } = renderAppAt('/admin/roles');

    await chooseAction(user, 'Team Lead', 'Delete');
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Delete' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/still has this role/i);
  });

  it('refuses the screen without roles.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['tasks.view'] })));
    renderAppAt('/admin/roles');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });
});

describe('role editor', () => {
  it('EMP-S118: does not offer a permission the administrator does not hold', async () => {
    api();
    renderAppAt('/admin/roles/new');

    expect(await screen.findByRole('heading', { name: 'New role' })).toBeInTheDocument();
    expect(screen.queryByRole('checkbox', { name: /audit log/ })).not.toBeInTheDocument();
    expect(screen.queryByText(/audit log/)).not.toBeInTheDocument();
    expect(box('View tasks')).toBeEnabled();
  });

  it('EMP-S138: says how many people a save will affect', async () => {
    api();
    renderAppAt('/admin/roles/r1');

    expect(await screen.findByText('Saving affects 6 employees.')).toBeInTheDocument();
  });

  it('creates a role and returns to the list', async () => {
    const calls = api({ 'POST /api/v1/roles': { status: 201, body: detail(0) } });
    const { user } = renderAppAt('/admin/roles/new');

    await user.type(await screen.findByLabelText(/^name/i), 'Team Lead');
    await user.click(box('View tasks'));
    await user.click(screen.getByRole('button', { name: 'Save role' }));

    expect(await screen.findByRole('heading', { name: 'Roles' })).toBeInTheDocument();
    expect(calls).toContain('POST /api/v1/roles');
  });

  it('EMP-S130: offers to reload after somebody else changed the role', async () => {
    api({ 'PUT /api/v1/roles/r1': { status: 409, body: { errorCode: 'CONCURRENCY_CONFLICT' } } });
    const { user } = renderAppAt('/admin/roles/r1');

    await user.type(await screen.findByLabelText(/description/i), 'Changed');
    await user.click(screen.getByRole('button', { name: 'Save role' }));

    expect(await screen.findByRole('button', { name: 'Reload' })).toBeInTheDocument();
  });
});
