import { Alert, Box, Button, Paper, Stack, Typography } from '@mui/material';
import { Link } from 'react-router';
import { useAuth } from '@/features/auth/AuthContext';
import { ChangePasswordFields } from '@/features/auth/ChangePasswordFields';
import { useChangePasswordForm } from '@/features/auth/useChangePasswordForm';
import { useMinPasswordLength } from '@/features/auth/useMinPasswordLength';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Messages } from '@/shared/constants/messages';
import { softShadow } from '@/shared/theme/theme';

function FormActions(props: { isForced: boolean; isBusy: boolean }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ mt: 2, justifyContent: 'flex-end' }}>
      {!props.isForced && (
        <Button component={Link} to={AppRoutes.Dashboard}>
          {Messages.cancel}
        </Button>
      )}
      <Button type="submit" variant="contained" size="large" loading={props.isBusy}>
        {Messages.updatePassword}
      </Button>
    </Stack>
  );
}

export function ChangePasswordPage(): React.JSX.Element | null {
  const { state } = useAuth();
  const { form, error, submit } = useChangePasswordForm();
  const minLength = useMinPasswordLength();
  if (state.status !== 'authenticated') return null;
  const { email, displayName, mustChangePassword } = state.user;

  return (
    <Box sx={{ maxWidth: 560, mx: 'auto' }}>
      <Typography variant="h4" component="h1" gutterBottom>
        {Messages.changePassword}
      </Typography>
      {mustChangePassword && (
        <Alert severity="info" sx={{ mb: 2 }}>
          {Messages.mustChange}
        </Alert>
      )}
      <Paper variant="outlined" sx={{ p: { xs: 2, sm: 4 }, boxShadow: softShadow }}>
        <form noValidate onSubmit={(event) => void submit(event)}>
          <ChangePasswordFields form={form} owner={{ email, displayName, minLength }} />
          {error !== null && <Alert severity="error">{error}</Alert>}
          <FormActions isForced={mustChangePassword} isBusy={form.formState.isSubmitting} />
        </form>
      </Paper>
    </Box>
  );
}
