import { screen } from '@testing-library/react';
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

const roles = [
  { id: 'r1', name: 'Developer' },
  { id: 'r2', name: 'Manager' },
];

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(hr),
    'GET /api/v1/employees/e1': { status: 200, body: person },
    'GET /api/v1/roles': { status: 200, body: roles },
    'GET /api/v1/employees/e1/manager-options': {
      status: 200,
      body: [{ id: 'm1', displayName: 'Ravi Rao', canApproveLeave: false }],
    },
    'PUT /api/v1/employees/e1': { status: 200, body: person },
    ...routes,
  });

describe('employee roles and manager', () => {
  it('says that the changes were saved', async () => {
    api({ 'PUT /api/v1/employees/e1/roles': { status: 200, body: person } });
    const { user } = renderAppAt('/employees/e1');

    await user.click(await screen.findByRole('radio', { name: 'Manager' }));
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    expect(await screen.findByText('Changes saved.')).toBeInTheDocument();
  });

  it('saves the chosen role', async () => {
    const calls = api({ 'PUT /api/v1/employees/e1/roles': { status: 200, body: person } });
    const { user } = renderAppAt('/employees/e1');

    await user.click(await screen.findByRole('radio', { name: 'Manager' }));
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    expect(calls).toContain('PUT /api/v1/employees/e1/roles');
  });

  it('EMP-S60: warns that the chosen manager cannot approve leave but still saves', async () => {
    const calls = api({ 'PUT /api/v1/employees/e1/manager': { status: 200, body: person } });
    const { user } = renderAppAt('/employees/e1');

    await user.click(await screen.findByRole('combobox', { name: 'Reporting manager' }));
    await user.click(screen.getByRole('option', { name: 'Ravi Rao' }));

    expect(screen.getByText('This manager cannot approve leave.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Save changes' }));
    expect(calls).toContain('PUT /api/v1/employees/e1/manager');
  });
});
