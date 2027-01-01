import { useLookup, type Option } from './data';
import type { Field } from './Input';
import { AskButton, toBody } from './kit';

const applyFields = (types: Option[]): Field[] => [
  { name: 'leaveTypeId', label: 'Leave type', type: 'select', options: types, required: true },
  { name: 'fromDate', label: 'From', type: 'date', required: true },
  { name: 'toDate', notBefore: 'fromDate', label: 'To', type: 'date', required: true },
  {
    name: 'halfDay',
    label: 'Half day',
    type: 'select',
    options: [{ value: 'true', label: 'Yes' }],
  },
  { name: 'reason', maxLength: 500, label: 'Reason', type: 'multiline' },
];

export function ApplyLeave(): React.JSX.Element {
  const types = useLookup('leaveTypes');
  return (
    <AskButton
      label="Apply for leave"
      variant="contained"
      fields={applyFields(types)}
      call={(values) => ({
        path: '/leave',
        method: 'POST',
        body: { ...toBody(values), halfDay: values['halfDay'] === 'true' },
      })}
    />
  );
}

const compOffFields: Field[] = [
  { name: 'workedDate', label: 'Off day you worked', type: 'date', required: true },
  {
    name: 'days',
    label: 'Days',
    type: 'select',
    options: [
      { value: '1', label: '1' },
      { value: '0.5', label: '0.5' },
    ],
    required: true,
  },
  { name: 'reason', maxLength: 500, label: 'Reason', type: 'multiline', required: true },
];

export function RequestCompOff(): React.JSX.Element {
  return (
    <AskButton
      label="Request comp-off"
      variant="outlined"
      fields={compOffFields}
      call={(values) => ({ path: '/leave/compoff', method: 'POST', body: toBody(values) })}
    />
  );
}
