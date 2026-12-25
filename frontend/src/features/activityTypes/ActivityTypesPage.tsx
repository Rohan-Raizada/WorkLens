import { Add } from '@mui/icons-material';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { listActivityTypes, type ActivityType } from '@/features/activityTypes/activityTypesApi';
import { ActivityTypesTable } from '@/features/activityTypes/ActivityTypesTable';
import { ActivityTypeDialog } from '@/features/activityTypes/ActivityTypeDialog';
import { ActivityTypeStatusDialog } from '@/features/activityTypes/ActivityTypeStatusDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

function Heading({ onNew }: { onNew: () => void }): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {ActivityTypeMessages.title}
      </Typography>
      <Button variant="contained" startIcon={<Add />} onClick={onNew}>
        {ActivityTypeMessages.newType}
      </Button>
    </Stack>
  );
}

type Open = { kind: 'edit'; type: ActivityType | null } | { kind: 'status'; type: ActivityType };

interface DialogsProps {
  open: Open | null;
  onClose: () => void;
}

function Dialogs({ open, onClose }: DialogsProps): React.JSX.Element | null {
  if (open === null) return null;
  return open.kind === 'edit' ? (
    <ActivityTypeDialog type={open.type} onClose={onClose} />
  ) : (
    <ActivityTypeStatusDialog type={open.type} onClose={onClose} />
  );
}

function ActivityTypes({ types }: { types: ActivityType[] }): React.JSX.Element {
  const [open, setOpen] = useState<Open | null>(null);
  return (
    <Stack spacing={3}>
      <Heading
        onNew={() => {
          setOpen({ kind: 'edit', type: null });
        }}
      />
      {types.length === 0 && <Alert severity="info">{ActivityTypeMessages.empty}</Alert>}
      <ActivityTypesTable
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

export function ActivityTypesPage(): React.JSX.Element {
  const types = useQuery({ queryKey: ['activityTypes'], queryFn: listActivityTypes });
  if (types.isError) return <LoadFailed onRetry={() => void types.refetch()} />;
  if (types.data === undefined) return <FullPageSpinner />;
  return <ActivityTypes types={types.data} />;
}
