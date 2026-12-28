import { Alert, Button, Stack, TextField } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';
import { useAct } from '@/features/work/data';
import { AuthLayout } from '@/shared/components/AuthLayout';
import { AppRoutes } from '@/shared/constants/appRoutes';

function Ask(): React.JSX.Element {
  const [email, setEmail] = useState('');
  const act = useAct({ silent: true });
  const send = (event: React.SyntheticEvent): void => {
    event.preventDefault();
    act.mutate({ path: '/auth/forgot-password', method: 'POST', body: { email } });
  };
  if (act.isSuccess) {
    return <Alert severity="success">If that account exists, a link is on its way.</Alert>;
  }
  return (
    <Stack component="form" spacing={2} onSubmit={send}>
      {act.isError && <Alert severity="error">The request failed. Please try again.</Alert>}
      <TextField
        label="Email"
        type="email"
        value={email}
        onChange={(event) => {
          setEmail(event.target.value);
        }}
      />
      <Button type="submit" variant="contained" disabled={email === ''} loading={act.isPending}>
        Send link
      </Button>
    </Stack>
  );
}

export function ForgotPasswordPage(): React.JSX.Element {
  return (
    <AuthLayout title="Forgot password" subtitle="We will mail you a link to choose a new one.">
      <Ask />
      <Button component={Link} to={AppRoutes.Login} sx={{ mt: 2 }}>
        Back to sign in
      </Button>
    </AuthLayout>
  );
}
