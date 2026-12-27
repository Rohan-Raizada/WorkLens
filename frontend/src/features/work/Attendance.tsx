import { ActionMenu } from './ActionMenu';
import { Button } from '@mui/material';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Loaded } from './kit';

interface Attendee {
  employeeId: string;
  name: string;
  attended: boolean;
}

const columns: Column<Attendee>[] = [
  ['Name', (row) => row.name],
  ['Attended', (row) => (row.attended ? 'Yes' : 'No')],
];

export function Attendance(props: { eventId: string; onClose: () => void }): React.JSX.Element {
  const people = useApi<Attendee[]>(`/events/${props.eventId}/attendees`);
  const mark = (row: Attendee): React.ReactNode => (
    <ActionMenu
      name={row.name}
      actions={[
        {
          label: row.attended ? 'Mark absent' : 'Mark present',
          call: {
            path: `/events/${props.eventId}/attendees/${row.employeeId}?attended=${String(!row.attended)}`,
            method: 'POST',
          },
        },
      ]}
    />
  );
  return (
    <>
      <Button onClick={props.onClose}>Close attendance</Button>
      <Loaded query={people}>
        {(rows) => <DataTable label="Attendance" rows={rows} columns={columns} actions={mark} />}
      </Loaded>
    </>
  );
}
