import type { CurrentUser } from '@/features/auth/authTypes';
import { signOutMarker } from '@/features/auth/signOutMarker';
import { apiRequest, setAccessToken } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

interface TokenReply {
  accessToken: string;
}

export interface PasswordChange {
  currentPassword: string;
  newPassword: string;
}

export const getCurrentUser = (): Promise<CurrentUser> => apiRequest(ApiRoutes.Me);

export const getPasswordPolicy = (): Promise<{ minLength: number }> =>
  apiRequest(ApiRoutes.PasswordPolicy);

export async function login(email: string, password: string): Promise<CurrentUser> {
  const reply = await apiRequest<TokenReply & { user: CurrentUser }>(ApiRoutes.Login, {
    method: 'POST',
    body: { email, password },
  });
  setAccessToken(reply.accessToken);
  signOutMarker.clear();
  return reply.user;
}

/** The token is dropped whatever happens; the marker stays until the server has ended the session. */
export async function logout(): Promise<void> {
  signOutMarker.set();
  try {
    await apiRequest(ApiRoutes.Logout, { method: 'POST' });
    signOutMarker.clear();
  } finally {
    setAccessToken(null);
  }
}

export async function changePassword(change: PasswordChange): Promise<CurrentUser> {
  const reply = await apiRequest<TokenReply>(ApiRoutes.PasswordChange, {
    method: 'POST',
    body: change,
  });
  setAccessToken(reply.accessToken);
  return getCurrentUser();
}
