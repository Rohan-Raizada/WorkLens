import { ActionMenu } from './ActionMenu';
import { Button } from '@mui/material';
import { useAuth } from '@/features/auth/AuthContext';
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

interface Props {
  eventId: string;
  canManage: boolean;
  onClose: () => void;
}

/** Organisers mark anyone; everyone else only their own row. */
function useMayMark(canManage: boolean): (row: Attendee) => boolean {
  const { state } = useAuth();
  const ownId = state.status === 'authenticated' ? state.user.id : null;
  return (row) => canManage || row.employeeId === ownId;
}

export function Attendance(props: Props): React.JSX.Element {
  const mayMark = useMayMark(props.canManage);
  const people = useApi<Attendee[]>(`/events/${props.eventId}/attendees`);
  const mark = (row: Attendee): React.ReactNode =>
    mayMark(row) && (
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
