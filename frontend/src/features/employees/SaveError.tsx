import { Alert, Button } from '@mui/material';
import { errorCodeOf } from '@/shared/api/ApiError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor } from '@/shared/constants/messages';

/** A version conflict also offers to load what the other person saved. */
export function SaveError(props: { error: Error; onReload: () => void }): React.JSX.Element {
  const code = errorCodeOf(props.error);
  const reload = code === ErrorCodes.ConcurrencyConflict && (
    <Button color="inherit" onClick={props.onReload}>
      {EmployeeMessages.reload}
    </Button>
  );
  return (
    <Alert severity="error" action={reload}>
      {errorMessageFor(code)}
    </Alert>
  );
}
