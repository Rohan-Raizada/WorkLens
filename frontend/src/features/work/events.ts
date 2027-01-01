import type { Option } from './data';
import type { Field } from './Input';
import { toBody, type Values } from './kit';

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
  eventType: string;
  mandatory: boolean;
  teamId: string | null;
  activityTypeId: string | null;
}

const types = ['MEETING', 'TRAINING', 'TOWN_HALL', 'CELEBRATION', 'OTHER'];

export const typeLabel = (type: string): string => type.replace('_', ' ');

const baseFields: Field[] = [
  { name: 'title', minLength: 3, maxLength: 150, label: 'Title', required: true },
  { name: 'description', maxLength: 2000, label: 'Description', type: 'multiline' },
  { name: 'startsAt', label: 'Starts', type: 'datetime-local', required: true },
  { name: 'endsAt', notBefore: 'startsAt', label: 'Ends', type: 'datetime-local', required: true },
  { name: 'location', maxLength: 200, label: 'Location' },
  { name: 'capacity', min: 1, whole: true, label: 'Places', type: 'number' },
  {
    name: 'eventType',
    label: 'Type',
    type: 'select',
    options: types.map((value) => ({ value, label: typeLabel(value) })),
  },
  {
    name: 'mandatory',
    label: 'Attendance',
    type: 'select',
    options: [{ value: 'true', label: 'Mandatory' }],
  },
];

/** The fields of the event form; teams decide who is eligible, the activity type logs attendance. */
export const eventFields = (teams: Option[], activities: Option[]): Field[] => [
  ...baseFields,
  { name: 'teamId', label: 'Only for team', type: 'select', options: teams },
  {
    name: 'activityTypeId',
    label: 'Log attendance as',
    type: 'select',
    options: activities,
  },
];

export const eventBody = (values: Values): Record<string, string | boolean | null> => ({
  ...toBody(values),
  mandatory: values['mandatory'] === 'true',
});

export const eventValues = (event: CompanyEvent): Values => ({
  title: event.title,
  description: event.description ?? '',
  startsAt: event.startsAt.slice(0, 16),
  endsAt: event.endsAt.slice(0, 16),
  location: event.location ?? '',
  capacity: event.capacity === null ? '' : String(event.capacity),
  eventType: event.eventType,
  mandatory: event.mandatory ? 'true' : '',
  teamId: event.teamId ?? '',
  activityTypeId: event.activityTypeId ?? '',
});
