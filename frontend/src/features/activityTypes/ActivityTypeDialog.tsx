import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import {
  initialValues,
  isValidActivityType,
  type FieldsProps,
} from '@/features/activityTypes/activityTypeForm';
import { ActivityTypeFields } from '@/features/activityTypes/ActivityTypeFields';
import { saveActivityType, type ActivityType } from '@/features/activityTypes/activityTypesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface DialogProps {
  type: ActivityType | null;
  onClose: () => void;
}

type TypeForm = FieldsProps & { save: UseMutationResult<void, Error, void> };

function useActivityTypeForm({ type, onClose }: DialogProps): TypeForm {
  const [values, setValues] = useState(() => initialValues(type));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveActivityType(type, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const change: FieldsProps['change'] = (patch) => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, change, save };
}

export function ActivityTypeDialog(props: DialogProps): React.JSX.Element {
  const { type, onClose } = props;
  const { values, change, save } = useActivityTypeForm(props);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{type === null ? ActivityTypeMessages.newType : type.name}</DialogTitle>
      <DialogContent>
        {save.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(save.error))}</Alert>}
        <ActivityTypeFields values={values} change={change} isExisting={type !== null} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{Messages.cancel}</Button>
        <Button
          variant="contained"
          disabled={!isValidActivityType(values)}
          loading={save.isPending}
          onClick={() => {
            save.mutate();
          }}
        >
          {ActivityTypeMessages.save}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
