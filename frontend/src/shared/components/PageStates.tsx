import { Alert, Box, Button, CircularProgress } from '@mui/material';
import { Messages } from '@/shared/constants/messages';

export function FullPageSpinner(): React.JSX.Element {
  return (
    <Box sx={{ display: 'flex', justifyContent: 'center', p: 8 }}>
      <CircularProgress aria-label={Messages.loading} />
    </Box>
  );
}

export function LoadFailed({ onRetry }: { onRetry: () => void }): React.JSX.Element {
  const retry = <Button onClick={onRetry}>{Messages.retry}</Button>;
  return (
    <Alert severity="error" action={retry}>
      {Messages.loadFailed}
    </Alert>
  );
}
