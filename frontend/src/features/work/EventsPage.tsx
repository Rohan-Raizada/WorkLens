import { Chip } from '@mui/material';
import { useState } from 'react';
import { Attendance } from './Attendance';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { EventActions, type EventRights } from './EventActions';
import { NewEventButton } from './EventForm';
import { typeLabel, type CompanyEvent } from './events';
import { Loaded, Page } from './kit';

const dayAndTime = { dateStyle: 'medium', timeStyle: 'short' } as const;

/** One column for both ends; the date is not repeated for an event within a day. */
function period({ startsAt, endsAt }: CompanyEvent): string {
  const start = new Date(startsAt);
  const end = new Date(endsAt);
  const until =
    start.toDateString() === end.toDateString()
      ? end.toLocaleTimeString([], { timeStyle: 'short' })
      : end.toLocaleString([], dayAndTime);
  return `${start.toLocaleString([], dayAndTime)} – ${until}`;
}

/** Only a cancelled event needs its status said. */
function Title({ event }: { event: CompanyEvent }): React.JSX.Element {
  return (
    <>
      {event.title}
      {event.status === 'CANCELLED' && <Chip size="small" label="Cancelled" sx={{ ml: 1 }} />}
    </>
  );
}

const places = (event: CompanyEvent): string =>
  event.capacity === null
    ? String(event.registered)
    : `${String(event.registered)} / ${String(event.capacity)}`;

const columns: Column<CompanyEvent>[] = [
  ['Title', (row) => <Title event={row} />],
  ['Type', (row) => typeLabel(row.eventType) + (row.mandatory ? ' · mandatory' : '')],
  ['When', (row) => period(row)],
  ['Location', (row) => row.location],
  ['Registered', places],
];

export function EventsPage(props: EventRights): React.JSX.Element {
  const [marking, setMarking] = useState<string | null>(null);
  const events = useApi<CompanyEvent[]>('/events');
  const actions = (row: CompanyEvent): React.ReactNode => (
    <EventActions {...props} event={row} onMark={setMarking} />
  );
  return (
    <Page title="Events" actions={props.canManage && <NewEventButton />}>
      <Loaded query={events}>
        {(rows) => <DataTable label="Events" rows={rows} columns={columns} actions={actions} />}
      </Loaded>
      {marking !== null && (
        <Attendance
          eventId={marking}
          canManage={props.canManage}
          onClose={() => {
            setMarking(null);
          }}
        />
      )}
    </Page>
  );
}
