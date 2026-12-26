import { Alert, Stack } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { LeaveTypeDialog } from '@/features/leaveTypes/LeaveTypeDialog';
import {
  listLeaveTypes,
  setLeaveTypeActive,
  type LeaveType,
} from '@/features/leaveTypes/leaveTypesApi';
import { LeaveTypesTable } from '@/features/leaveTypes/LeaveTypesTable';
import { ListHeading } from '@/shared/components/ListHeading';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { StatusToggleDialog } from '@/shared/components/StatusToggleDialog';
import { LeaveTypeMessages } from '@/shared/constants/referenceMessages';

type Open = { kind: 'edit'; type: LeaveType | null } | { kind: 'status'; type: LeaveType };

function Dialogs(props: { open: Open | null; onClose: () => void }): React.JSX.Element | null {
  const { open, onClose } = props;
  if (open === null) return null;
  if (open.kind === 'edit') return <LeaveTypeDialog type={open.type} onClose={onClose} />;
  const { type } = open;
  return (
    <StatusToggleDialog
      name={type.name}
      isActive={type.isActive}
      apply={(isActive) => setLeaveTypeActive(type, isActive)}
      onClose={onClose}
    />
  );
}

function LeaveTypes({ types }: { types: LeaveType[] }): React.JSX.Element {
  const [open, setOpen] = useState<Open | null>(null);
  return (
    <Stack spacing={3}>
      <ListHeading
        title={LeaveTypeMessages.title}
        newLabel={LeaveTypeMessages.newType}
        onNew={() => {
          setOpen({ kind: 'edit', type: null });
        }}
      />
      {types.length === 0 && <Alert severity="info">{LeaveTypeMessages.empty}</Alert>}
      <LeaveTypesTable
        types={types}
        onEdit={(type) => {
          setOpen({ kind: 'edit', type });
        }}
        onToggle={(type) => {
          setOpen({ kind: 'status', type });
        }}
      />
      <Dialogs
        open={open}
        onClose={() => {
          setOpen(null);
        }}
      />
    </Stack>
  );
}

export function LeaveTypesPage(): React.JSX.Element {
  const types = useQuery({ queryKey: ['leaveTypes'], queryFn: listLeaveTypes });
  if (types.isError) return <LoadFailed onRetry={() => void types.refetch()} />;
  if (types.data === undefined) return <FullPageSpinner />;
  return <LeaveTypes types={types.data} />;
}
