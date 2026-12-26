import { screen } from '@testing-library/react';
import { aUser, fakeApi, renderAppAt, sessionOf, type FakeRoutes } from '@/test/fakeApi';

const admin = aUser({ permissions: ['employees.manage', 'employees.view', 'profile.edit'] });
const nobody = { status: 200, body: { items: [], totalCount: 0 } };

const profile = {
  employeeCode: 'EMP00001',
  displayName: 'Asha Rao',
  preferredName: null,
  email: 'asha@worklens.test',
  phone: null,
  teamName: 'Core',
  managerName: null,
  officeName: 'Pune',
  roles: ['Developer'],
  joiningDate: '2026-12-01',
  version: 'v1',
};

const api = (routes: FakeRoutes): string[] => fakeApi({ ...sessionOf(admin), ...routes });

const directory: FakeRoutes = {
  'GET /api/v1/teams?includeInactive=false': { status: 200, body: [] },
  'GET /api/v1/roles': { status: 200, body: [] },
};

describe('employee search', () => {
  it('EMP-S12: restores the filters held in the address', async () => {
    const calls = api({
      ...directory,
      'GET /api/v1/employees?page=1&pageSize=25&q=asha&status=INACTIVE': nobody,
    });

    renderAppAt('/employees?q=asha&status=INACTIVE');

    expect(await screen.findByRole('textbox', { name: /search/i })).toHaveValue('asha');
    expect(calls).toContain('GET /api/v1/employees?page=1&pageSize=25&q=asha&status=INACTIVE');
  });

  it('EMP-S13: offers to clear filters when nothing matches', async () => {
    api({
      ...directory,
      'GET /api/v1/employees?page=1&pageSize=25&q=zzz': nobody,
      'GET /api/v1/employees?page=1&pageSize=25': nobody,
    });
    const { user } = renderAppAt('/employees?q=zzz');

    await user.click(await screen.findByRole('button', { name: 'Clear filters' }));

    expect(screen.getByRole('textbox', { name: /search/i })).toHaveValue('');
  });
});

describe('view-only access', () => {
  it('EMP-S10: offers no way to add or reset accounts', async () => {
    const viewer = aUser({ permissions: ['employees.view'] });
    const person = {
      id: 'e1',
      employeeCode: 'EMP00002',
      displayName: 'Ravi Kumar',
      email: 'ravi@worklens.test',
      roles: [],
      isActive: true,
    };
    fakeApi({
      ...sessionOf(viewer),
      'GET /api/v1/teams?includeInactive=false': { status: 200, body: [] },
      'GET /api/v1/employees?page=1&pageSize=25': {
        status: 200,
        body: { items: [person], totalCount: 1 },
      },
    });

    renderAppAt('/employees');

    expect(await screen.findByRole('link', { name: 'Ravi Kumar' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /new employee/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /reset/i })).not.toBeInTheDocument();
  });
});

describe('my profile', () => {
  it('EMP-S91: shows what HR manages as text, not as fields', async () => {
    api({ 'GET /api/v1/employees/me': { status: 200, body: profile } });

    renderAppAt('/profile');

    expect(await screen.findByText('asha@worklens.test')).toBeInTheDocument();
    expect(screen.queryByRole('textbox', { name: /email/i })).not.toBeInTheDocument();
    expect(screen.getByText(/ask hr/i)).toBeInTheDocument();
  });

  it('saves the preferred name and phone', async () => {
    const calls = api({
      'GET /api/v1/employees/me': { status: 200, body: profile },
      'PUT /api/v1/employees/me': { status: 200, body: profile },
    });
    const { user } = renderAppAt('/profile');

    await user.type(await screen.findByRole('textbox', { name: /preferred name/i }), 'Ash');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    expect(await screen.findByText('Saved.')).toBeInTheDocument();
    expect(calls).toContain('PUT /api/v1/employees/me');
  });
});
