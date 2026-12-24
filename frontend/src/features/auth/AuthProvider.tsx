import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { AuthContext, type AuthContextValue } from '@/features/auth/AuthContext';
import * as authApi from '@/features/auth/authApi';
import type { AuthState } from '@/features/auth/authTypes';
import { endSession, restoreSession } from '@/features/auth/restoreSession';
import { onSessionExpired } from '@/shared/api/apiClient';

type AuthActions = Pick<AuthContextValue, 'signIn' | 'signOut' | 'updatePassword'>;

function useAuthActions(setState: (state: AuthState) => void): AuthActions {
  return useMemo(
    () => ({
      signIn: async (email, password) => {
        setState({ status: 'authenticated', user: await authApi.login(email, password) });
      },
      signOut: async () => {
        setState(await endSession());
      },
      updatePassword: async (change) => {
        setState({ status: 'authenticated', user: await authApi.changePassword(change) });
      },
    }),
    [setState],
  );
}

export function AuthProvider({ children }: { children: ReactNode }): React.JSX.Element {
  const [state, setState] = useState<AuthState>({ status: 'loading' });
  const actions = useAuthActions(setState);
  const reload = useCallback(() => {
    setState({ status: 'loading' });
    void restoreSession().then(setState);
  }, []);

  useEffect(() => {
    onSessionExpired(() => {
      setState({ status: 'anonymous', reason: 'expired' });
    });
    void restoreSession().then(setState);
  }, []);

  const value = useMemo(() => ({ state, reload, ...actions }), [state, reload, actions]);
  return <AuthContext value={value}>{children}</AuthContext>;
}
