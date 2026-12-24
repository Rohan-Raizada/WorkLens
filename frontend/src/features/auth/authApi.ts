import type { CurrentUser } from '@/features/auth/authTypes';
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
  return reply.user;
}

export async function logout(): Promise<void> {
  await apiRequest(ApiRoutes.Logout, { method: 'POST' });
  setAccessToken(null);
}

export async function changePassword(change: PasswordChange): Promise<CurrentUser> {
  const reply = await apiRequest<TokenReply>(ApiRoutes.PasswordChange, {
    method: 'POST',
    body: change,
  });
  setAccessToken(reply.accessToken);
  return getCurrentUser();
}
