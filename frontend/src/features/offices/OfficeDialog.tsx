import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { OfficeFields } from '@/features/offices/OfficeFields';
import { saveOffice, type Office, type OfficeInput } from '@/features/offices/officesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { OfficeMessages } from '@/shared/constants/officeMessages';

interface DialogProps {
  office: Office | null;
  onClose: () => void;
}

interface OfficeForm {
  values: OfficeInput;
  change: (patch: Partial<OfficeInput>) => void;
  save: UseMutationResult<void, Error, void>;
}

function useOfficeForm({ office, onClose }: DialogProps): OfficeForm {
  const [values, setValues] = useState<OfficeInput>(() => ({
    code: office?.code ?? '',
    name: office?.name ?? '',
    timeZoneId: office?.timeZoneId ?? Intl.DateTimeFormat().resolvedOptions().timeZone,
  }));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveOffice(office, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const change = (patch: Partial<OfficeInput>): void => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, change, save };
}

function Actions(props: {
  isIncomplete: boolean;
  isPending: boolean;
  onCancel: () => void;
  onSave: () => void;
}): React.JSX.Element {
  return (
    <DialogActions>
      <Button onClick={props.onCancel}>{Messages.cancel}</Button>
      <Button
        variant="contained"
        disabled={props.isIncomplete}
        loading={props.isPending}
        onClick={props.onSave}
      >
        {OfficeMessages.save}
      </Button>
    </DialogActions>
  );
}

export function OfficeDialog(props: DialogProps): React.JSX.Element {
  const { office, onClose } = props;
  const { values, change, save } = useOfficeForm(props);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{office === null ? OfficeMessages.newOffice : office.name}</DialogTitle>
      <DialogContent>
        {save.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(save.error))}</Alert>}
        <OfficeFields
          values={values}
          change={change}
          isExisting={office !== null}
          hasStaff={(office?.staffCount ?? 0) > 0}
        />
      </DialogContent>
      <Actions
        isIncomplete={values.code.trim() === '' || values.name.trim() === ''}
        isPending={save.isPending}
        onCancel={onClose}
        onSave={() => {
          save.mutate();
        }}
      />
    </Dialog>
  );
}
