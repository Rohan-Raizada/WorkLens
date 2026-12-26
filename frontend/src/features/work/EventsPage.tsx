import { Chip } from '@mui/material';
import { useState } from 'react';
import { Attendance } from './Attendance';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { EventActions, type EventRights } from './EventActions';
import { eventFields, type CompanyEvent } from './events';
import { AskButton, Loaded, Page, toBody } from './kit';

const when = (value: string): string => new Date(value).toLocaleString();

const places = (event: CompanyEvent): string =>
  event.capacity === null
    ? String(event.registered)
    : `${String(event.registered)} / ${String(event.capacity)}`;

const columns: Column<CompanyEvent>[] = [
  ['Title', (row) => row.title],
  ['Starts', (row) => when(row.startsAt)],
  ['Ends', (row) => when(row.endsAt)],
  ['Location', (row) => row.location],
  ['Registered', places],
  ['Status', (row) => <Chip size="small" label={row.status} />],
];

function NewEvent(): React.JSX.Element {
  return (
    <AskButton
      label="New event"
      variant="contained"
      fields={eventFields}
      call={(values) => ({ path: '/events', method: 'POST', body: toBody(values) })}
    />
  );
}

export function EventsPage(props: EventRights): React.JSX.Element {
  const [marking, setMarking] = useState<string | null>(null);
  const events = useApi<CompanyEvent[]>('/events');
  const actions = (row: CompanyEvent): React.ReactNode => (
    <EventActions {...props} event={row} onMark={setMarking} />
  );
  return (
    <Page title="Events" actions={props.canManage && <NewEvent />}>
      <Loaded query={events}>
        {(rows) => <DataTable label="Events" rows={rows} columns={columns} actions={actions} />}
      </Loaded>
      {marking !== null && (
        <Attendance
          eventId={marking}
          onClose={() => {
            setMarking(null);
          }}
        />
      )}
    </Page>
  );
}
