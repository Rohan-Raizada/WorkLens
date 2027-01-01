import { render, screen, type RenderResult } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { AppRoot } from '@/app/AppRoot';
import { resetApiClient } from '@/shared/api/apiClient';
import type { CurrentUser } from '@/features/auth/authTypes';

export interface FakeReply {
  status: number;
  body?: unknown;
  headers?: Record<string, string>;
}

export type FakeRoutes = Record<string, FakeReply | FakeReply[]>;

/** Replaces the network. Each key is "METHOD /path"; a list of replies is consumed in order. */
export function fakeApi(routes: FakeRoutes): string[] {
  const calls: string[] = [];
  const respond = (input: string, init?: RequestInit): Promise<Response> => {
    const key = `${init?.method ?? 'GET'} ${input}`;
    calls.push(key);
    const entry = routes[key];
    const reply = Array.isArray(entry) ? (entry.length > 1 ? entry.shift() : entry[0]) : entry;
    const { status, body, headers = {} } = reply ?? { status: 404 };
    const text = body === undefined ? null : JSON.stringify(body);
    return Promise.resolve(new Response(text, { status, headers }));
  };
  vi.stubGlobal('fetch', respond);
  resetApiClient();
  return calls;
}

export function aUser(overrides: Partial<CurrentUser> = {}): CurrentUser {
  return {
    id: '1',
    displayName: 'Meera Nair',
    email: 'meera@worklens.test',
    permissions: [],
    mustChangePassword: false,
    ...overrides,
  };
}

export const noSession: FakeRoutes = {
  'POST /api/v1/auth/refresh': { status: 401, body: { errorCode: 'AUTH_REFRESH_INVALID' } },
};

export function sessionOf(user: CurrentUser): FakeRoutes {
  return {
    'POST /api/v1/auth/refresh': { status: 200, body: { accessToken: 'token', expiresIn: 900 } },
    'GET /api/v1/auth/me': { status: 200, body: user },
    'GET /api/v1/auth/password-policy': { status: 200, body: { minLength: 12, maxLength: 128 } },
    'POST /api/v1/auth/logout': { status: 204 },
  };
}

export function renderAppAt(path: string): RenderResult & { user: UserEvent } {
  const user = userEvent.setup();
  const view = render(
    <MemoryRouter initialEntries={[path]}>
      <AppRoot />
    </MemoryRouter>,
  );
  return { ...view, user };
}

export async function signInWith(user: UserEvent, password: string): Promise<void> {
  await user.type(await screen.findByLabelText(/^email/i), 'meera@worklens.test');
  await user.type(screen.getByLabelText(/^password/i, { selector: 'input' }), password);
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
}
