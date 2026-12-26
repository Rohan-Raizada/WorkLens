import { Alert, Stack } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { BlockerTypeDialog } from '@/features/blockerTypes/BlockerTypeDialog';
import {
  listBlockerTypes,
  setBlockerTypeActive,
  type BlockerType,
} from '@/features/blockerTypes/blockerTypesApi';
import { BlockerTypesTable } from '@/features/blockerTypes/BlockerTypesTable';
import { ListHeading } from '@/shared/components/ListHeading';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { StatusToggleDialog } from '@/shared/components/StatusToggleDialog';
import { BlockerTypeMessages } from '@/shared/constants/referenceMessages';

type Open = { kind: 'edit'; type: BlockerType | null } | { kind: 'status'; type: BlockerType };

function Dialogs(props: { open: Open | null; onClose: () => void }): React.JSX.Element | null {
  const { open, onClose } = props;
  if (open === null) return null;
  if (open.kind === 'edit') return <BlockerTypeDialog type={open.type} onClose={onClose} />;
  const { type } = open;
  return (
    <StatusToggleDialog
      name={type.name}
      isActive={type.isActive}
      apply={(isActive) => setBlockerTypeActive(type, isActive)}
      onClose={onClose}
    />
  );
}

function BlockerTypes({ types }: { types: BlockerType[] }): React.JSX.Element {
  const [open, setOpen] = useState<Open | null>(null);
  return (
    <Stack spacing={3}>
      <ListHeading
        title={BlockerTypeMessages.title}
        newLabel={BlockerTypeMessages.newType}
        onNew={() => {
          setOpen({ kind: 'edit', type: null });
        }}
      />
      {types.length === 0 && <Alert severity="info">{BlockerTypeMessages.empty}</Alert>}
      <BlockerTypesTable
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

export function BlockerTypesPage(): React.JSX.Element {
  const types = useQuery({ queryKey: ['blockerTypes'], queryFn: listBlockerTypes });
  if (types.isError) return <LoadFailed onRetry={() => void types.refetch()} />;
  if (types.data === undefined) return <FullPageSpinner />;
  return <BlockerTypes types={types.data} />;
}
