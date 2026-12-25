import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation } from '@tanstack/react-query';
import { CredentialDialog } from '@/features/employees/CredentialDialog';
import { resetPassword, type EmployeeSummary } from '@/features/employees/employeesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface ResetProps {
  person: EmployeeSummary;
  onClose: () => void;
}

function Actions(props: {
  isPending: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}): React.JSX.Element {
  return (
    <DialogActions>
      <Button onClick={props.onCancel}>{Messages.cancel}</Button>
      <Button variant="contained" loading={props.isPending} onClick={props.onConfirm}>
        {EmployeeMessages.reset}
      </Button>
    </DialogActions>
  );
}

export function ResetPasswordDialog({ person, onClose }: ResetProps): React.JSX.Element {
  const mutation = useMutation({ mutationFn: () => resetPassword(person.id) });
  if (mutation.isSuccess) {
    return <CredentialDialog credential={mutation.data} onDone={onClose} />;
  }
  return (
    <Dialog open onClose={onClose}>
      <DialogTitle>{EmployeeMessages.resetTitle(person.displayName)}</DialogTitle>
      <DialogContent>
        {mutation.isError ? (
          <Alert severity="error">{errorMessageFor(errorCodeOf(mutation.error))}</Alert>
        ) : (
          EmployeeMessages.resetDetail
        )}
      </DialogContent>
      <Actions
        isPending={mutation.isPending}
        onCancel={onClose}
        onConfirm={() => {
          mutation.mutate();
        }}
      />
    </Dialog>
  );
}
