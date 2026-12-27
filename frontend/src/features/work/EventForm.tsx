import { Button } from '@mui/material';
import { useState } from 'react';
import { useLookup } from './data';
import { eventBody, eventFields, eventValues, type CompanyEvent } from './events';
import { EntityDialog } from './kit';

/** The dialog that creates an event, or changes the one given. */
export function EventDialog(props: {
  event?: CompanyEvent;
  onClose: () => void;
}): React.JSX.Element {
  const { event } = props;
  const teams = useLookup('teams');
  const activities = useLookup('activityTypes');
  return (
    <EntityDialog
      title={event ? 'Edit' : 'New event'}
      fields={eventFields(teams, activities)}
      {...(event ? { initial: eventValues(event) } : {})}
      call={(values) => ({
        path: event ? `/events/${event.id}` : '/events',
        method: event ? 'PUT' : 'POST',
        body: eventBody(values),
      })}
      onClose={props.onClose}
    />
  );
}

export function NewEventButton(): React.JSX.Element {
  const [isOpen, setIsOpen] = useState(false);
  return (
    <>
      <Button
        variant="contained"
        onClick={() => {
          setIsOpen(true);
        }}
      >
        New event
      </Button>
      {isOpen && (
        <EventDialog
          onClose={() => {
            setIsOpen(false);
          }}
        />
      )}
    </>
  );
}
