import { Alert, Button, Stack } from '@mui/material';
import { useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router';
import { useAct } from '@/features/work/data';
import { errorCodeOf } from '@/shared/api/ApiError';
import { AuthLayout } from '@/shared/components/AuthLayout';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { errorMessageFor } from '@/shared/constants/messages';
import { Input } from '@/features/work/Input';

function NewPassword({ token }: { token: string }): React.JSX.Element {
  const [password, setPassword] = useState('');
  const act = useAct({ silent: true });
  const save = (event: React.SyntheticEvent): void => {
    event.preventDefault();
    const body = { token, newPassword: password };
    act.mutate({ path: '/auth/reset-password', method: 'POST', body });
  };
  if (act.isSuccess) return <Alert severity="success">Your password has been changed.</Alert>;
  return (
    <Stack component="form" spacing={2} onSubmit={save}>
      {act.error !== null && (
        <Alert severity="error">{errorMessageFor(errorCodeOf(act.error))}</Alert>
      )}
      <Input
        field={{ name: 'newPassword', label: 'New password', type: 'password' }}
        value={password}
        onChange={setPassword}
      />
      <Button type="submit" variant="contained" disabled={password === ''} loading={act.isPending}>
        Change password
      </Button>
    </Stack>
  );
}

function tokenFromHash(hash: string): string {
  return new URLSearchParams(hash.slice(1)).get('token') ?? '';
}

/** Removes the #fragment from the address bar without adding a history entry. */
function useClearHash(): void {
  const { hash, pathname } = useLocation();
  const navigate = useNavigate();
  useEffect(() => {
    if (hash !== '') void navigate(pathname, { replace: true });
  }, [hash, pathname, navigate]);
}

/** The token arrives in the URL fragment, which servers never see; it is kept in memory only. */
function useResetToken(): string {
  const { hash } = useLocation();
  const [token] = useState(() => tokenFromHash(hash));
  useClearHash();
  return token;
}

export function ResetPasswordPage(): React.JSX.Element {
  const token = useResetToken();
  return (
    <AuthLayout title="Choose a new password" subtitle="The link can be used once.">
      <NewPassword token={token} />
      <Button component={Link} to={AppRoutes.Login} sx={{ mt: 2 }}>
        Go to sign in
      </Button>
    </AuthLayout>
  );
}
