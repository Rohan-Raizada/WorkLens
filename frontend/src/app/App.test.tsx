import { screen, waitFor, within } from '@testing-library/react';
import { aUser, fakeApi, noSession, renderAppAt, sessionOf, signInWith } from '@/test/fakeApi';

const loginReply = (user: ReturnType<typeof aUser>): { status: number; body: unknown } => ({
  status: 200,
  body: { accessToken: 'token', expiresIn: 900, user },
});

const menu = async (): Promise<(string | null)[]> => {
  const navigation = await screen.findByRole('navigation', { name: 'Main' });
  return within(navigation)
    .getAllByRole('link')
    .map((link) => link.textContent);
};

describe('signing in', () => {
  it('shows the sign-in form when there is no session', async () => {
    fakeApi(noSession);
    renderAppAt('/');

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1, name: 'WorkLens' })).toBeInTheDocument();
  });

  it('AUTH-S15: after a failure shows an alert, focuses email and clears the password', async () => {
    fakeApi({
      ...noSession,
      'POST /api/v1/auth/login': {
        status: 401,
        body: { errorCode: 'AUTH_INVALID_CREDENTIALS' },
      },
    });
    const { user } = renderAppAt('/login');

    await signInWith(user, 'wrong-password');

    expect(await screen.findByRole('alert')).toHaveTextContent(/email or password is incorrect/i);
    expect(screen.getByLabelText(/^email/i)).toHaveFocus();
    expect(screen.getByLabelText(/^password/i, { selector: 'input' })).toHaveValue('');
  });

  it('AUTH-S08: sends a user with a temporary password to change it', async () => {
    const forced = aUser({ mustChangePassword: true });
    fakeApi({ ...sessionOf(forced), ...noSession, 'POST /api/v1/auth/login': loginReply(forced) });
    const { user } = renderAppAt('/login');

    await signInWith(user, 'Temporary-1234!');

    expect(await screen.findByRole('heading', { name: 'Change password' })).toBeInTheDocument();
  });

  it('AUTH-S11: returns to the page that was asked for', async () => {
    const member = aUser({ permissions: ['tasks.view'] });
    fakeApi({ ...noSession, 'POST /api/v1/auth/login': loginReply(member) });
    const { user } = renderAppAt('/login?returnUrl=%2Ftasks%3Fstatus%3DTODO');

    await signInWith(user, 'A-Good-Password1!');

    expect(await screen.findByRole('heading', { name: 'Tasks' })).toBeInTheDocument();
  });
});

describe('guards', () => {
  it('AUTH-S59: a forced user cannot reach other pages and sees no menu', async () => {
    fakeApi(sessionOf(aUser({ mustChangePassword: true, permissions: ['tasks.view'] })));
    renderAppAt('/tasks');

    expect(await screen.findByRole('heading', { name: 'Change password' })).toBeInTheDocument();
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument();
  });

  it('AUTH-S88: shows no protected content while the user is still loading', () => {
    fakeApi(sessionOf(aUser({ permissions: ['employees.view'] })));
    renderAppAt('/employees');

    expect(screen.getByRole('progressbar')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Employees' })).not.toBeInTheDocument();
  });

  it('AUTH-S78: refuses a page without its permission and omits it from the menu', async () => {
    fakeApi(sessionOf(aUser()));
    renderAppAt('/employees');

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument();
    await expect(menu()).resolves.not.toContain('Employees');
  });
});

describe('menu', () => {
  it('AUTH-S90: lists exactly what the permissions allow, without an admin group', async () => {
    const permissions = [
      'worklogs.create',
      'tasks.view',
      'projects.view',
      'events.view',
      'notifications.view',
      'reports.view.self',
    ];
    fakeApi(sessionOf(aUser({ permissions })));
    renderAppAt('/');

    await expect(menu()).resolves.toEqual([
      'Home',
      'My Day',
      'Tasks',
      'Projects',
      'Events',
      'Reports',
    ]);
    expect(screen.queryByText('Admin')).not.toBeInTheDocument();
  });

  it('AUTH-S91: shows only Audit log in the admin group for audit.view', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['audit.view'] })));
    renderAppAt('/');

    await expect(menu()).resolves.toEqual(['Home', 'Audit log']);
    expect(screen.getByText('Admin')).toBeInTheDocument();
  });

  it('AUTH-S92: shows only Home and the user menu with no permissions', async () => {
    fakeApi(sessionOf(aUser()));
    renderAppAt('/');

    await expect(menu()).resolves.toEqual(['Home']);
    expect(screen.getByRole('button', { name: 'Meera Nair' })).toBeInTheDocument();
  });

  it.each([
    { who: 'keeps a switched-off feature for the system administrator', keepsAll: true },
    { who: 'hides a switched-off feature from everyone else', keepsAll: false },
  ])('$who', async ({ keepsAll }) => {
    fakeApi({
      ...sessionOf(aUser({ permissions: ['tasks.view'] })),
      'GET /api/v1/overview/switches': { status: 200, body: [{ key: 'tasks', enabled: false }] },
      'GET /api/v1/overview/work': {
        status: 200,
        body: { tracksWork: false, keepsAllFeatures: keepsAll },
      },
    });
    renderAppAt('/');

    await waitFor(async () => {
      await expect(menu()).resolves.toEqual(keepsAll ? ['Home', 'Tasks'] : ['Home']);
    });
  });

  it('signs out from the user menu', async () => {
    const calls = fakeApi(sessionOf(aUser()));
    const { user } = renderAppAt('/');

    await user.click(await screen.findByRole('button', { name: 'Meera Nair' }));
    await user.click(screen.getByRole('menuitem', { name: 'Sign out' }));

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument();
    expect(calls).toContain('POST /api/v1/auth/logout');
  });
});

describe('changing the password', () => {
  const fill = async (
    user: ReturnType<typeof renderAppAt>['user'],
    confirm: string,
  ): Promise<void> => {
    await user.type(await screen.findByLabelText(/^current password/i), 'Temporary-1234!');
    await user.type(screen.getByLabelText(/^new password/i), 'Replacement-5678?');
    await user.type(screen.getByLabelText(/^confirm new password/i), confirm);
    await user.click(screen.getByRole('button', { name: 'Update password' }));
  };

  it('AUTH-S62: shows an inline error and sends nothing when the two differ', async () => {
    const calls = fakeApi(sessionOf(aUser({ mustChangePassword: true })));
    const { user } = renderAppAt('/change-password');

    await fill(user, 'Something-else-99!');

    expect(await screen.findByText('The passwords do not match.')).toBeInTheDocument();
    expect(calls).not.toContain('POST /api/v1/auth/change-password');
  });

  it('opens the home page with the menu after a successful change', async () => {
    const forced = aUser({ mustChangePassword: true });
    fakeApi({
      ...sessionOf(forced),
      'GET /api/v1/auth/me': [
        { status: 200, body: forced },
        { status: 200, body: aUser() },
      ],
      'POST /api/v1/auth/change-password': {
        status: 200,
        body: { accessToken: 'fresh', expiresIn: 900 },
      },
    });
    const { user } = renderAppAt('/change-password');

    await fill(user, 'Replacement-5678?');

    await waitFor(() => {
      expect(screen.getByRole('navigation', { name: 'Main' })).toBeInTheDocument();
    });
  });
});

describe('home and feedback', () => {
  it('leaves moving between screens to the menu', async () => {
    fakeApi(sessionOf(aUser({ permissions: ['tasks.view'] })));
    renderAppAt('/');

    await screen.findByRole('navigation', { name: 'Main' });

    expect(screen.queryByRole('region', { name: 'Jump to' })).not.toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: /tasks/i })).toHaveLength(1);
  });

  it('ticks password rules off while the new password is typed', async () => {
    fakeApi(sessionOf(aUser({ mustChangePassword: true })));
    const { user } = renderAppAt('/change-password');

    await user.type(await screen.findByLabelText(/^new password/i), 'Ab1!');

    expect(screen.getByRole('listitem', { name: 'Met: A number' })).toBeInTheDocument();
    expect(
      screen.getByRole('listitem', { name: 'Not met: 12 characters or more' }),
    ).toBeInTheDocument();
  });

  it('switches between light and dark', async () => {
    fakeApi(noSession);
    const { user } = renderAppAt('/login');

    await user.click(await screen.findByRole('button', { name: 'Use dark mode' }));

    expect(screen.getByRole('button', { name: 'Use light mode' })).toBeInTheDocument();
  });
});

describe('server trouble', () => {
  it('offers a retry instead of the sign-in form when the session cannot be checked', async () => {
    fakeApi({ 'POST /api/v1/auth/refresh': { status: 503 } });
    renderAppAt('/');

    expect(await screen.findByRole('button', { name: 'Try again' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Sign in' })).not.toBeInTheDocument();
  });

  it('signs out on screen even when the server cannot confirm it, and says so', async () => {
    fakeApi({ ...sessionOf(aUser()), 'POST /api/v1/auth/logout': { status: 503 } });
    const { user } = renderAppAt('/');

    await user.click(await screen.findByRole('button', { name: 'Meera Nair' }));
    await user.click(screen.getByRole('menuitem', { name: 'Sign out' }));

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent(/could not be reached/i);
  });

  it('finishes an unconfirmed sign-out on the next load instead of restoring the session', async () => {
    fakeApi({ ...sessionOf(aUser()), 'POST /api/v1/auth/logout': { status: 503 } });
    const view = renderAppAt('/');
    await view.user.click(await screen.findByRole('button', { name: 'Meera Nair' }));
    await view.user.click(screen.getByRole('menuitem', { name: 'Sign out' }));
    await screen.findByRole('button', { name: 'Sign in' });
    view.unmount();

    const calls = fakeApi(sessionOf(aUser()));
    renderAppAt('/');

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument();
    expect(calls).toEqual(['POST /api/v1/auth/logout']);
  });
});

describe('too many attempts', () => {
  it('AUTH-S12: counts down and blocks sign-in until the wait is over', async () => {
    fakeApi({
      ...noSession,
      'POST /api/v1/auth/login': {
        status: 429,
        body: { errorCode: 'AUTH_RATE_LIMITED' },
        headers: { 'Retry-After': '2' },
      },
    });
    const { user } = renderAppAt('/login');

    await signInWith(user, 'A-Guess-1234!');

    expect(await screen.findByRole('alert')).toHaveTextContent('Try again in 2 seconds');
    expect(screen.getByRole('button', { name: 'Sign in' })).toBeDisabled();
    await waitFor(
      () => {
        expect(screen.getByRole('button', { name: 'Sign in' })).toBeEnabled();
      },
      { timeout: 4000 },
    );
  });
});
