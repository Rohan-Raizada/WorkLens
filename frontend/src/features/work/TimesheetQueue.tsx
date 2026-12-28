import { ActionMenu } from './ActionMenu';
import { Chip } from '@mui/material';
import { hours, useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Decide } from './Decide';
import { Loaded } from './kit';

export interface Sheet {
  id: string | null;
  employeeName: string;
  weekStart: string;
  status: string;
  totalMinutes: number;
  expectedMinutes: number;
  comment: string | null;
}

const columns: Column<Sheet>[] = [
  ['Employee', (row) => row.employeeName],
  ['Week of', (row) => row.weekStart],
  ['Logged', (row) => hours(row.totalMinutes)],
  ['Status', (row) => <Chip size="small" label={row.status} />],
];

const unlockReason = [{ name: 'text', maxLength: 500, label: 'Reason', required: true } as const];

function action(row: Sheet): React.ReactNode {
  const path = `/timesheets/${row.id ?? ''}`;
  if (row.status !== 'APPROVED') return <Decide path={`${path}/decision`} />;
  return (
    <ActionMenu
      actions={[
        {
          label: 'Unlock',
          fields: unlockReason,
          ask: (values) => ({ path: `${path}/unlock`, method: 'POST', body: values }),
        },
      ]}
    />
  );
}

export function TimesheetQueue(): React.JSX.Element {
  const queue = useApi<Sheet[]>('/timesheets/team');
  return (
    <Loaded query={queue}>
      {(rows) => (
        <DataTable label="Team timesheets" rows={rows} columns={columns} actions={action} />
      )}
    </Loaded>
  );
}
