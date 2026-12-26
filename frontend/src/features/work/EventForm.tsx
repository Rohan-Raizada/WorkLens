import { useLookup } from './data';
import { eventBody, eventFields, eventValues, type CompanyEvent } from './events';
import { AskButton } from './kit';

export function EventForm({ event }: { event?: CompanyEvent }): React.JSX.Element {
  const teams = useLookup('teams');
  const activities = useLookup('activityTypes');
  return (
    <AskButton
      label={event ? 'Edit' : 'New event'}
      variant={event ? 'text' : 'contained'}
      fields={eventFields(teams, activities)}
      {...(event ? { initial: eventValues(event) } : {})}
      call={(values) => ({
        path: event ? `/events/${event.id}` : '/events',
        method: event ? 'PUT' : 'POST',
        body: eventBody(values),
      })}
    />
  );
}
