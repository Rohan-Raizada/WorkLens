import * as authApi from '@/features/auth/authApi';
import type { AuthState } from '@/features/auth/authTypes';
import { signOutMarker } from '@/features/auth/signOutMarker';
import { refreshSession } from '@/shared/api/apiClient';

export async function endSession(): Promise<AuthState> {
  try {
    await authApi.logout();
    return { status: 'anonymous', reason: 'signedOut' };
  } catch {
    return { status: 'anonymous', reason: 'signOutUnconfirmed' };
  }
}

/** Turns the refresh cookie, if there is one, back into a signed-in user. */
export async function restoreSession(): Promise<AuthState> {
  if (signOutMarker.isSet()) return endSession();

  try {
    if (!(await refreshSession())) return { status: 'anonymous', reason: 'none' };
    return { status: 'authenticated', user: await authApi.getCurrentUser() };
  } catch {
    return { status: 'failed' };
  }
}
