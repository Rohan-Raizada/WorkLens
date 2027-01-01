import { ActionMenu, type Action } from './ActionMenu';
import { EventDialog } from './EventForm';
import type { CompanyEvent } from './events';

export interface EventRights {
  canManage: boolean;
  canMark: boolean;
}

type Props = EventRights & { event: CompanyEvent; onMark: (id: string) => void };

function manageActions(event: CompanyEvent): Action[] {
  return [
    { label: 'Edit', open: (close) => <EventDialog event={event} onClose={close} /> },
    {
      label: 'Cancel event',
      tone: 'error.main',
      call: { path: `/events/${event.id}/cancel`, method: 'POST' },
    },
  ];
}

/** Attendance opens once the event has begun; without organiser rights, only to check oneself in. */
function canOpenAttendance(event: CompanyEvent, { canMark, canManage }: EventRights): boolean {
  const hasStarted = new Date(event.startsAt) <= new Date();
  return canMark && event.status !== 'CANCELLED' && hasStarted && (canManage || event.isRegistered);
}

export function EventActions(props: Props): React.JSX.Element {
  const { event } = props;
  const isScheduled = event.status === 'SCHEDULED';
  const actions: Action[] = [];
  if (isScheduled && !(event.mandatory && event.isRegistered)) {
    const path = `/events/${event.id}/register?join=${String(!event.isRegistered)}`;
    const label = event.isRegistered ? 'Leave event' : 'Register';
    actions.push({ label, call: { path, method: 'POST' } });
  }
  if (canOpenAttendance(event, props)) {
    actions.push({
      label: 'Attendance',
      run: () => {
        props.onMark(event.id);
      },
    });
  }
  if (props.canManage && isScheduled) actions.push(...manageActions(event));
  return <ActionMenu name={event.title} actions={actions} />;
}
