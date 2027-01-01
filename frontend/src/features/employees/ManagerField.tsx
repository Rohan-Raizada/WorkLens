import { Alert, MenuItem, Stack, TextField } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listManagerOptions, type ManagerOption } from '@/features/employees/employeesApi';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

interface FieldProps {
  value: string;
  options: ManagerOption[];
  onChange: (id: string) => void;
}

function ManagerSelect({ value, options, onChange }: FieldProps): React.JSX.Element {
  // A value the list does not hold yet would be reported as out of range.
  const shown = options.some((option) => option.id === value) ? value : '';
  return (
    <TextField
      select
      label={EmployeeMessages.manager}
      value={shown}
      sx={{ minWidth: 280 }}
      onChange={(event) => {
        onChange(event.target.value);
      }}
    >
      <MenuItem value="">{EmployeeMessages.noManager}</MenuItem>
      {options.map((option) => (
        <MenuItem key={option.id} value={option.id}>
          {option.displayName}
        </MenuItem>
      ))}
    </TextField>
  );
}

function useManagerOptions(employeeId: string): ManagerOption[] {
  const options = useQuery({
    queryKey: ['manager-options', employeeId],
    queryFn: () => listManagerOptions(employeeId),
  });
  return options.data ?? [];
}

export function ManagerField(props: {
  employeeId: string;
  value: string;
  onChange: (id: string) => void;
}): React.JSX.Element {
  const options = useManagerOptions(props.employeeId);
  const cannotApprove = options.find((option) => option.id === props.value)?.canApproveLeave;
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      <ManagerSelect value={props.value} options={options} onChange={props.onChange} />
      {cannotApprove === false && (
        <Alert severity="warning">{EmployeeMessages.managerCannotApprove}</Alert>
      )}
    </Stack>
  );
}
