import type { Field } from './Input';
import type { Values } from './kit';

export interface CompanyEvent {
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

export const eventFields: Field[] = [
  { name: 'title', label: 'Title', required: true },
  { name: 'description', label: 'Description', type: 'multiline' },
  { name: 'startsAt', label: 'Starts', type: 'datetime-local', required: true },
  { name: 'endsAt', label: 'Ends', type: 'datetime-local', required: true },
  { name: 'location', label: 'Location' },
  { name: 'capacity', label: 'Places', type: 'number' },
];

export const eventValues = (event: CompanyEvent): Values => ({
  title: event.title,
  description: event.description ?? '',
  startsAt: event.startsAt.slice(0, 16),
  endsAt: event.endsAt.slice(0, 16),
  location: event.location ?? '',
  capacity: event.capacity === null ? '' : String(event.capacity),
});
