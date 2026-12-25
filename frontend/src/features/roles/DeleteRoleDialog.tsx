import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { deleteRole, type RoleSummary } from '@/features/roles/rolesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { RoleMessages } from '@/shared/constants/roleMessages';

function useDeletion(roleId: string, onDeleted: () => void): UseMutationResult<void, Error, void> {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: () => deleteRole(roleId),
    onSuccess: async () => {
      await queries.invalidateQueries();
      onDeleted();
    },
  });
}

interface ActionProps {
  isPending: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}

function ConfirmActions({ isPending, onCancel, onConfirm }: ActionProps): React.JSX.Element {
  return (
    <DialogActions>
      <Button onClick={onCancel}>{Messages.cancel}</Button>
      <Button color="error" variant="contained" loading={isPending} onClick={onConfirm}>
        {RoleMessages.delete}
      </Button>
    </DialogActions>
  );
}

export function DeleteRoleDialog({
  role,
  onClose,
}: {
  role: RoleSummary;
  onClose: () => void;
}): React.JSX.Element {
  const mutation = useDeletion(role.id, onClose);
  return (
    <Dialog open onClose={onClose}>
      <DialogTitle>{RoleMessages.deleteTitle(role.name)}</DialogTitle>
      <DialogContent>
        {mutation.isError ? (
          <Alert severity="error">{errorMessageFor(errorCodeOf(mutation.error))}</Alert>
        ) : (
          RoleMessages.deleteDetail
        )}
      </DialogContent>
      <ConfirmActions
        isPending={mutation.isPending}
        onCancel={onClose}
        onConfirm={() => {
          mutation.mutate();
        }}
      />
    </Dialog>
  );
}
