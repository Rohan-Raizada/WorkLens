import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import {
  initialLeaveType,
  isValidLeaveType,
  type FieldsProps,
} from '@/features/leaveTypes/leaveTypeForm';
import { LeaveTypeFields } from '@/features/leaveTypes/LeaveTypeFields';
import { saveLeaveType, type LeaveType } from '@/features/leaveTypes/leaveTypesApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { LeaveTypeMessages, ReferenceMessages } from '@/shared/constants/referenceMessages';

interface DialogProps {
  type: LeaveType | null;
  onClose: () => void;
}

export function LeaveTypeDialog({ type, onClose }: DialogProps): React.JSX.Element {
  const [values, setValues] = useState(() => initialLeaveType(type));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveLeaveType(type, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  const change: FieldsProps['change'] = (patch) => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return (
    <FormDialog
      title={type === null ? LeaveTypeMessages.newType : type.name}
      saveLabel={ReferenceMessages.save}
      canSave={isValidLeaveType(values)}
      isSaving={save.isPending}
      error={save.error}
      onSave={save.mutate}
      onClose={onClose}
    >
      <LeaveTypeFields values={values} change={change} isExisting={type !== null} />
    </FormDialog>
  );
}
