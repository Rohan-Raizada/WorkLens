import { Add } from '@mui/icons-material';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { DeactivateOfficeDialog } from '@/features/offices/DeactivateOfficeDialog';
import { OfficeDialog } from '@/features/offices/OfficeDialog';
import { listOffices, type Office } from '@/features/offices/officesApi';
import { OfficesTable } from '@/features/offices/OfficesTable';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { OfficeMessages } from '@/shared/constants/officeMessages';

function Heading({ onNew }: { onNew: () => void }): React.JSX.Element {
  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ alignItems: 'center', justifyContent: 'space-between' }}
    >
      <Typography variant="h4" component="h1">
        {OfficeMessages.title}
      </Typography>
      <Button variant="contained" startIcon={<Add />} onClick={onNew}>
        {OfficeMessages.newOffice}
      </Button>
    </Stack>
  );
}

type Open = { kind: 'edit'; office: Office | null } | { kind: 'deactivate'; office: Office } | null;

function Dialogs({ open, onClose }: { open: Open; onClose: () => void }): React.JSX.Element | null {
  if (open === null) return null;
  return open.kind === 'edit' ? (
    <OfficeDialog office={open.office} onClose={onClose} />
  ) : (
    <DeactivateOfficeDialog office={open.office} onClose={onClose} />
  );
}

function Offices({ offices }: { offices: Office[] }): React.JSX.Element {
  const [open, setOpen] = useState<Open>(null);
  return (
    <Stack spacing={3}>
      <Heading
        onNew={() => {
          setOpen({ kind: 'edit', office: null });
        }}
      />
      {offices.length === 0 && <Alert severity="info">{OfficeMessages.empty}</Alert>}
      <OfficesTable
        offices={offices}
        onEdit={(office) => {
          setOpen({ kind: 'edit', office });
        }}
        onDeactivate={(office) => {
          setOpen({ kind: 'deactivate', office });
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

export function OfficesPage(): React.JSX.Element {
  const offices = useQuery({ queryKey: ['offices'], queryFn: listOffices });
  if (offices.isError) return <LoadFailed onRetry={() => void offices.refetch()} />;
  if (offices.data === undefined) return <FullPageSpinner />;
  return <Offices offices={offices.data} />;
}
