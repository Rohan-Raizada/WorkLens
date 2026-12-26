import { Button, Chip } from '@mui/material';
import { useState } from 'react';
import {
  ActButton,
  AskButton,
  DataTable,
  EntityDialog,
  Loaded,
  Page,
  toBody,
  useApi,
  type Field,
} from './kit';

interface CompanyEvent {
  id: string;
  title: string;
  description: string | null;
  startsAt: string;
  endsAt: string;
  location: string | null;
  capacity: number | null;
  status: string;
  registered: number;
  isRegistered: boolean;
}

const fields: Field[] = [
  { name: 'title', label: 'Title', required: true },
  { name: 'description', label: 'Description', type: 'multiline' },
  { name: 'startsAt', label: 'Starts', type: 'datetime-local', required: true },
  { name: 'endsAt', label: 'Ends', type: 'datetime-local', required: true },
  { name: 'location', label: 'Location' },
  { name: 'capacity', label: 'Places', type: 'number' },
];

const when = (value: string): string => new Date(value).toLocaleString();

function Attendees({
  eventId,
  onClose,
}: {
  eventId: string;
  onClose: () => void;
}): React.JSX.Element {
  const people = useApi<{ employeeId: string; name: string; attended: boolean }[]>(
    `/events/${eventId}/attendees`,
  );
  return (
    <>
      <Button onClick={onClose}>Close attendance</Button>
      <Loaded query={people}>
        {(rows) => (
          <DataTable
            label="Attendance"
            rows={rows}
            columns={[
              ['Name', (row) => row.name],
              ['Attended', (row) => (row.attended ? 'Yes' : 'No')],
            ]}
            actions={(row) => (
              <ActButton
                label={row.attended ? 'Mark absent' : 'Mark present'}
                call={{
                  path: `/events/${eventId}/attendees/${row.employeeId}?attended=${String(!row.attended)}`,
                  method: 'POST',
                }}
              />
            )}
          />
        )}
      </Loaded>
    </>
  );
}

export function EventsPage(props: { canManage: boolean; canMark: boolean }): React.JSX.Element {
  const [isNew, setIsNew] = useState(false);
  const [marking, setMarking] = useState<string | null>(null);
  const events = useApi<CompanyEvent[]>('/events');
  return (
    <Page
      title="Events"
      actions={
        props.canManage && (
          <Button variant="contained" onClick={() => setIsNew(true)}>
            New event
          </Button>
        )
      }
    >
      <Loaded query={events}>
        {(rows) => (
          <DataTable
            label="Events"
            rows={rows}
            columns={[
              ['Title', (row) => row.title],
              ['Starts', (row) => when(row.startsAt)],
              ['Ends', (row) => when(row.endsAt)],
              ['Location', (row) => row.location],
              [
                'Registered',
                (row) => `${row.registered}${row.capacity === null ? '' : ` / ${row.capacity}`}`,
              ],
              ['Status', (row) => <Chip size="small" label={row.status} />],
            ]}
            actions={(row) => (
              <>
                {row.status === 'SCHEDULED' && (
                  <ActButton
                    label={row.isRegistered ? 'Leave event' : 'Register'}
                    call={{
                      path: `/events/${row.id}/register?join=${String(!row.isRegistered)}`,
                      method: 'POST',
                    }}
                  />
                )}
                {props.canMark && (
                  <Button size="small" onClick={() => setMarking(row.id)}>
                    Attendance
                  </Button>
                )}
                {props.canManage && row.status === 'SCHEDULED' && (
                  <>
                    <AskButton
                      label="Edit"
                      fields={fields}
                      initial={{
                        title: row.title,
                        description: row.description ?? '',
                        startsAt: row.startsAt.slice(0, 16),
                        endsAt: row.endsAt.slice(0, 16),
                        location: row.location ?? '',
                        capacity: row.capacity?.toString() ?? '',
                      }}
                      call={(values) => ({
                        path: `/events/${row.id}`,
                        method: 'PUT',
                        body: toBody(values),
                      })}
                    />
                    <ActButton
                      label="Cancel event"
                      call={{ path: `/events/${row.id}/cancel`, method: 'POST' }}
                    />
                  </>
                )}
              </>
            )}
          />
        )}
      </Loaded>
      {marking !== null && <Attendees eventId={marking} onClose={() => setMarking(null)} />}
      {isNew && (
        <EntityDialog
          title="New event"
          fields={fields}
          call={(values) => ({ path: '/events', method: 'POST', body: toBody(values) })}
          onClose={() => setIsNew(false)}
        />
      )}
    </Page>
  );
}
