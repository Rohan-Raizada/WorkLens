import { ArrowForward } from '@mui/icons-material';
import { Alert, Button, Collapse, TextField, Typography } from '@mui/material';
import type { UseFormReturn } from 'react-hook-form';
import { useAuth } from '@/features/auth/AuthContext';
import type { LoginForm } from '@/features/auth/schemas';
import { useLoginForm } from '@/features/auth/useLoginForm';
import { AuthLayout } from '@/shared/components/AuthLayout';
import { PasswordField } from '@/shared/components/PasswordField';
import { Messages } from '@/shared/constants/messages';

function LoginFields({ form }: { form: UseFormReturn<LoginForm> }): React.JSX.Element {
  const { errors } = form.formState;
  const { ref, ...email } = form.register('email');
  return (
    <>
      <TextField
        {...email}
        inputRef={ref}
        label={Messages.email}
        type="email"
        autoComplete="username"

        error={errors.email !== undefined}
        helperText={errors.email?.message}
        fullWidth
        margin="normal"
      />
      <PasswordField
        label={Messages.password}
        autoComplete="current-password"
        registration={form.register('password')}
        error={errors.password?.message}
      />
    </>
  );
}

function SignOutWarning(): React.JSX.Element | null {
  const { state } = useAuth();
  if (state.status !== 'anonymous' || state.reason !== 'signOutUnconfirmed') return null;
  return <Alert severity="warning">{Messages.signOutUnconfirmed}</Alert>;
}

export function LoginPage(): React.JSX.Element {
  const { form, error, submit } = useLoginForm();
  return (
    <AuthLayout title={Messages.signIn} subtitle={Messages.signInSubtitle}>
      <SignOutWarning />
      <form noValidate onSubmit={(event) => void submit(event)}>
        <LoginFields form={form} />
        <Collapse in={error !== null} unmountOnExit>
          <Alert severity="error" sx={{ mt: 1 }}>
            {error}
          </Alert>
        </Collapse>
        <Button
          type="submit"
          variant="contained"
          size="large"
          fullWidth
          loading={form.formState.isSubmitting}
          endIcon={<ArrowForward />}
          sx={{ mt: 2 }}
        >
          {Messages.signIn}
        </Button>
      </form>
      <Typography variant="body2" color="text.secondary" sx={{ mt: 3 }}>
        {Messages.accountHelp}
      </Typography>
    </AuthLayout>
  );
}
