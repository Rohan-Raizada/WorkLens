import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const hr = aUser({ permissions: ['employees.manage'] });

const person = {
  id: 'e1',
  employeeCode: 'EMP00001',
  displayName: 'Asha Rao',
  email: 'asha@worklens.test',
  joiningDate: '2026-01-05',
  isActive: true,
  roles: ['Developer'],
  roleIds: ['r1'],
  managerId: null,
  version: 'v1',
};

const shownOnce = 'Kq7-vMx2-Rt9b';

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(hr),
    'GET /api/v1/employees/e1': { status: 200, body: person },
    'GET /api/v1/roles': { status: 200, body: [{ id: 'r1', name: 'Developer' }] },
    'GET /api/v1/employees/e1/manager-options': { status: 200, body: [] },
    'GET /api/v1/employees?page=1&pageSize=25': {
      status: 200,
      body: { items: [person], totalCount: 1 },
    },
    ...routes,
  });

describe('employee details', () => {
  it('saves an edit and returns to the list', async () => {
    const calls = api({ 'PUT /api/v1/employees/e1': { status: 200, body: person } });
    const { user } = renderAppAt('/employees/e1');

    await user.type(await screen.findByLabelText(/^name/i), ' K');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    expect(await screen.findByRole('heading', { name: 'Employees' })).toBeInTheDocument();
    expect(calls).toContain('PUT /api/v1/employees/e1');
  });

  it('EMP-S33: keeps what was typed when somebody else saved first', async () => {
    api({
      'PUT /api/v1/employees/e1': { status: 409, body: { errorCode: 'CONCURRENCY_CONFLICT' } },
    });
    const { user } = renderAppAt('/employees/e1');

    await user.type(await screen.findByLabelText(/^name/i), ' K');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    expect(await screen.findByText(/somebody else changed this/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/^name/i)).toHaveValue('Asha Rao K');
    expect(screen.getByRole('button', { name: 'Reload' })).toBeInTheDocument();
  });

  it('asks before deactivating', async () => {
    const calls = api({ 'POST /api/v1/employees/e1/deactivate': { status: 204 } });
    const { user } = renderAppAt('/employees/e1');

    await user.click(await screen.findByRole('button', { name: 'Deactivate' }));
    const dialog = screen.getByRole('dialog');
    expect(calls).not.toContain('POST /api/v1/employees/e1/deactivate');
    await user.click(within(dialog).getByRole('button', { name: 'Deactivate' }));

    expect(calls).toContain('POST /api/v1/employees/e1/deactivate');
  });

  it('reactivates and shows the new temporary password', async () => {
    api({
      'GET /api/v1/employees/e1': { status: 200, body: { ...person, isActive: false } },
      'POST /api/v1/employees/e1/reactivate': {
        status: 200,
        body: { ...person, temporaryPassword: shownOnce },
      },
    });
    const { user } = renderAppAt('/employees/e1');

    await user.click(await screen.findByRole('button', { name: 'Reactivate' }));
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', { name: 'Reactivate' }),
    );

    expect(await screen.findByText(shownOnce)).toBeInTheDocument();
  });
});
