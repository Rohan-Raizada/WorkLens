import { ActionMenu } from './ActionMenu';
import { Chip } from '@mui/material';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Decide } from './Decide';
import { Loaded } from './kit';

interface Leave {
  id: string;
  employeeName: string;
  typeName: string;
  fromDate: string;
  toDate: string;
  days: number;
  reason: string | null;
  status: string;
  comment: string | null;
}

interface CompOff {
  id: string;
  employeeName: string;
  workedDate: string;
  days: number;
  reason: string;
  status: string;
}

const statusChip = (row: { status: string }): React.ReactNode => (
  <Chip size="small" label={row.status} />
);

const leaveColumns: Column<Leave>[] = [
  ['Employee', (row) => row.employeeName],
  ['Type', (row) => row.typeName],
  ['Dates', (row) => `${row.fromDate} to ${row.toDate}`],
  ['Days', (row) => row.days],
  ['Reason', (row) => row.reason],
  ['Status', statusChip],
  ['Comment', (row) => row.comment],
];

const teamAction = (row: Leave): React.ReactNode =>
  row.status === 'PENDING' && <Decide path={`/leave/${row.id}/decision`} />;

const ownAction = (row: Leave): React.ReactNode =>
  (row.status === 'PENDING' || row.status === 'APPROVED') && (
    <ActionMenu
      actions={[{ label: 'Cancel', call: { path: `/leave/${row.id}/cancel`, method: 'POST' } }]}
    />
  );

export function Requests({ team }: { team: boolean }): React.JSX.Element {
  const leave = useApi<Leave[]>(team ? '/leave/team' : '/leave');
  return (
    <Loaded query={leave}>
      {(rows) => (
        <DataTable
          label={team ? 'Team leave' : 'My leave'}
          rows={rows}
          columns={team ? leaveColumns : leaveColumns.slice(1)}
          actions={team ? teamAction : ownAction}
          {...(team ? { emptyText: 'No leave requests from your team.' } : {})}
        />
      )}
    </Loaded>
  );
}

const compOffColumns: Column<CompOff>[] = [
  ['Employee', (row) => row.employeeName],
  ['Worked on', (row) => row.workedDate],
  ['Days', (row) => row.days],
  ['Reason', (row) => row.reason],
  ['Status', statusChip],
];

const compOffAction = (row: CompOff): React.ReactNode =>
  row.status === 'PENDING' && <Decide path={`/leave/compoff/${row.id}/decision`} />;

export function CompOffs({ team }: { team: boolean }): React.JSX.Element {
  const credits = useApi<CompOff[]>(team ? '/leave/compoff/team' : '/leave/compoff');
  return (
    <Loaded query={credits}>
      {(rows) => (
        <DataTable
          label={team ? 'Team comp-off' : 'My comp-off'}
          rows={rows}
          columns={compOffColumns}
          {...(team
            ? { actions: compOffAction, emptyText: 'No comp-off requests from your team.' }
            : {})}
        />
      )}
    </Loaded>
  );
}
