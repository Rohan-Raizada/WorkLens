import { screen, within } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const hr = aUser({ permissions: ['employees.manage'] });

const person = {
  id: 'e1',
  employeeCode: 'EMP00001',
  displayName: 'Asha Rao',
  email: 'asha@worklens.test',
  roles: ['Developer'],
  isActive: true,
};

const shownOnce = 'Kq7-vMx2-Rt9b';
const credential = { ...person, temporaryPassword: shownOnce };

const api = (routes: FakeRoutes = {}): string[] =>
  fakeApi({
    ...sessionOf(hr),
    'GET /api/v1/employees?page=1&pageSize=25': {
      status: 200,
      body: { items: [person], totalCount: 1 },
    },
    'GET /api/v1/roles': {
      status: 200,
      body: [{ id: 'r1', name: 'Developer', permissionCount: 21, isSystem: false }],
    },
    'POST /api/v1/employees': { status: 201, body: credential },
    ...routes,
  });

async function fillForm(user: ReturnType<typeof renderAppAt>['user']): Promise<void> {
  await user.type(await screen.findByLabelText(/^first name/i), 'Asha');
  await user.type(screen.getByLabelText(/^last name/i), 'Rao');
  await user.type(screen.getByLabelText(/^email/i), 'asha@worklens.test');
  await user.click(screen.getByRole('checkbox', { name: /Developer/ }));
  await user.click(screen.getByRole('button', { name: 'Create account' }));
}

describe('employees', () => {
  it('lists people with their roles', async () => {
    api();
    renderAppAt('/employees');

    const row = await screen.findByRole('row', { name: /Asha Rao/ });
    expect(within(row).getByText('Developer')).toBeInTheDocument();
  });

  it('refuses the screen without employees.manage', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['employees.view'] })));
    renderAppAt('/employees');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
  });

  it('EMP-S154: shows the temporary password until Done is pressed', async () => {
    api();
    const { user } = renderAppAt('/employees/new');

    await fillForm(user);

    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText(shownOnce)).toBeInTheDocument();
    await user.keyboard('{Escape}');
    await user.click(within(dialog).getByRole('button', { name: 'Copy password' }));
    await expect(navigator.clipboard.readText()).resolves.toBe(shownOnce);
    await user.click(within(dialog).getByRole('button', { name: 'Done' }));
    expect(await screen.findByRole('heading', { name: 'Employees' })).toBeInTheDocument();
  });

  it('EMP-S30: puts a duplicate email message on the email field', async () => {
    api({
      'POST /api/v1/employees': { status: 409, body: { errorCode: 'EMP_EMAIL_DUPLICATE' } },
    });
    const { user } = renderAppAt('/employees/new');

    await fillForm(user);

    const email = await screen.findByLabelText(/^email/i);
    expect(await screen.findByText(/already exists/i)).toBeInTheDocument();
    expect(email).toHaveFocus();
  });

  it('asks before resetting a password, then shows the new one', async () => {
    api({ 'POST /api/v1/employees/e1/reset-password': { status: 200, body: credential } });
    const { user } = renderAppAt('/employees');

    await user.click(await screen.findByRole('button', { name: 'Reset password for Asha Rao' }));
    await user.click(screen.getByRole('button', { name: 'Reset password' }));

    expect(await screen.findByText(shownOnce)).toBeInTheDocument();
  });
});
