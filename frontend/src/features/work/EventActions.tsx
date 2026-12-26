import { Button } from '@mui/material';
import { eventFields, eventValues, type CompanyEvent } from './events';
import { ActButton, AskButton, toBody } from './kit';

export interface EventRights {
  canManage: boolean;
  canMark: boolean;
}

function Manage({ event }: { event: CompanyEvent }): React.JSX.Element {
  return (
    <>
      <AskButton
        label="Edit"
        fields={eventFields}
        initial={eventValues(event)}
        call={(values) => ({ path: `/events/${event.id}`, method: 'PUT', body: toBody(values) })}
      />
      <ActButton
        label="Cancel event"
        call={{ path: `/events/${event.id}/cancel`, method: 'POST' }}
      />
    </>
  );
}

export function EventActions(
  props: EventRights & { event: CompanyEvent; onMark: (id: string) => void },
): React.JSX.Element {
  const { event } = props;
  const isScheduled = event.status === 'SCHEDULED';
  const join = `/events/${event.id}/register?join=${String(!event.isRegistered)}`;
  return (
    <>
      {isScheduled && (
        <ActButton
          label={event.isRegistered ? 'Leave event' : 'Register'}
          call={{ path: join, method: 'POST' }}
        />
      )}
      {props.canMark && event.status !== 'CANCELLED' && (
        <Button
          size="small"
          onClick={() => {
            props.onMark(event.id);
          }}
        >
          Attendance
        </Button>
      )}
      {props.canManage && isScheduled && <Manage event={event} />}
    </>
  );
}
