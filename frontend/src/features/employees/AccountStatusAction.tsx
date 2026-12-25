import { Button } from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ConfirmActionDialog } from '@/features/employees/ConfirmActionDialog';
import { CredentialDialog } from '@/features/employees/CredentialDialog';
import {
  deactivateEmployee,
  reactivateEmployee,
  type EmployeeDetail,
} from '@/features/employees/employeesApi';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

interface ActionProps {
  person: EmployeeDetail;
  onClose: () => void;
}

function DeactivateDialog({ person, onClose }: ActionProps): React.JSX.Element {
  const queries = useQueryClient();
  const action = useMutation({
    mutationFn: () => deactivateEmployee(person),
    onSuccess: async () => {
      await queries.invalidateQueries();
      onClose();
    },
  });
  return (
    <ConfirmActionDialog
      title={EmployeeMessages.deactivateTitle(person.displayName)}
      detail={EmployeeMessages.deactivateDetail}
      confirmLabel={EmployeeMessages.deactivate}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={onClose}
    />
  );
}

/** The page is refreshed only after Done, so the password stays on screen until then. */
function ReactivateDialog({ person, onClose }: ActionProps): React.JSX.Element {
  const queries = useQueryClient();
  const action = useMutation({ mutationFn: () => reactivateEmployee(person.id) });
  if (action.isSuccess) {
    const done = (): void => {
      void queries.invalidateQueries();
      onClose();
    };
    return <CredentialDialog credential={action.data} onDone={done} />;
  }
  return (
    <ConfirmActionDialog
      title={EmployeeMessages.reactivateTitle(person.displayName)}
      detail={EmployeeMessages.reactivateDetail}
      confirmLabel={EmployeeMessages.reactivate}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={onClose}
    />
  );
}

export function AccountStatusAction({ person }: { person: EmployeeDetail }): React.JSX.Element {
  // Which dialog is open is remembered, so a refresh cannot swap it for the other one.
  const [open, setOpen] = useState<'deactivate' | 'reactivate' | null>(null);
  const next = person.isActive ? 'deactivate' : 'reactivate';
  const close = (): void => {
    setOpen(null);
  };
  return (
    <>
      <Button
        variant="outlined"
        color={person.isActive ? 'error' : 'primary'}
        onClick={() => {
          setOpen(next);
        }}
      >
        {EmployeeMessages[next]}
      </Button>
      {open === 'deactivate' && <DeactivateDialog person={person} onClose={close} />}
      {open === 'reactivate' && <ReactivateDialog person={person} onClose={close} />}
    </>
  );
}
