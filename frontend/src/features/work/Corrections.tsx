import { Chip, Stack, Typography } from '@mui/material';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Decide } from './Decide';
import { AskButton, Loaded } from './kit';

interface Correction {
  id: string;
  employeeName: string;
  weekStart: string;
  reason: string;
  changes: string;
  status: string;
  comment: string | null;
}

const columns: Column<Correction>[] = [
  ['Employee', (row) => row.employeeName],
  ['Week of', (row) => row.weekStart],
  ['Reason', (row) => row.reason],
  ['What needs to change', (row) => row.changes],
  ['Status', (row) => <Chip size="small" label={row.status} />],
  ['Comment', (row) => row.comment],
];

const decide = (row: Correction): React.ReactNode =>
  row.status === 'PENDING' && <Decide path={`/corrections/${row.id}/decision`} />;

export function RequestCorrection({ sheetId }: { sheetId: string }): React.JSX.Element {
  return (
    <AskButton
      label="Request correction"
      fields={[
        {
          name: 'reason',
          minLength: 10,
          maxLength: 500,
          label: 'Reason (10 characters or more)',
          required: true,
        },
        {
          name: 'changes',
          minLength: 10,
          maxLength: 1000,
          label: 'What needs to change',
          type: 'multiline',
          required: true,
        },
      ]}
      call={(values) => ({ path: `/corrections/${sheetId}`, method: 'POST', body: values })}
    />
  );
}

/** The caller's own requests, or those of the team to decide. */
export function Corrections({ isTeam }: { isTeam: boolean }): React.JSX.Element {
  const list = useApi<Correction[]>(isTeam ? '/corrections/team' : '/corrections');
  const title = isTeam ? 'Correction requests' : 'My correction requests';
  return (
    <Stack spacing={1}>
      <Typography variant="h6">{title}</Typography>
      <Loaded query={list}>
        {(rows) => (
          <DataTable
            label={title}
            rows={rows}
            columns={columns}
            {...(isTeam ? { actions: decide } : {})}
          />
        )}
      </Loaded>
    </Stack>
  );
}
