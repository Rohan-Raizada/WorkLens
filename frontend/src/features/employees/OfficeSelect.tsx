import { TextField } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listOfficeOptions } from '@/features/employees/employeesApi';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

/** Shown once an office exists. */
export function OfficeSelect(props: {
  value: string;
  onChange: (officeId: string) => void;
}): React.JSX.Element | null {
  const offices = useQuery({ queryKey: ['office-options'], queryFn: listOfficeOptions });
  const all = offices.data ?? [];
  const choices = all.filter((office) => office.isActive || office.id === props.value);
  if (choices.length === 0) return null;
  return (
    <TextField
      select
      label={EmployeeMessages.office}
      value={props.value}
      slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
    >
      <option value="">{EmployeeMessages.chooseOffice}</option>
      {choices.map((office) => (
        <option key={office.id} value={office.id}>
          {office.name}
        </option>
      ))}
    </TextField>
  );
}
