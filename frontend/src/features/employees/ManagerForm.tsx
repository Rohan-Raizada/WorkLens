import { Alert, MenuItem, Stack, TextField } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import {
  listManagerOptions,
  setManager,
  type EmployeeDetail,
  type ManagerOption,
} from '@/features/employees/employeesApi';
import { SaveButton } from '@/features/employees/SaveButton';
import { SaveError } from '@/features/employees/SaveError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

interface FieldProps {
  value: string;
  options: ManagerOption[];
  onChange: (id: string) => void;
}

function ManagerField({ value, options, onChange }: FieldProps): React.JSX.Element {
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

export function ManagerForm(props: {
  person: EmployeeDetail;
  onReload: () => void;
}): React.JSX.Element {
  const { person } = props;
  const [chosen, setChosen] = useState(person.managerId ?? '');
  const options = useManagerOptions(person.id);
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: () => setManager(person, chosen === '' ? null : chosen),
    onSuccess: () => queries.invalidateQueries(),
  });
  const cannotApprove = options.find((option) => option.id === chosen)?.canApproveLeave;
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      {save.isError && <SaveError error={save.error} onReload={props.onReload} />}
      <ManagerField value={chosen} options={options} onChange={setChosen} />
      {cannotApprove === false && (
        <Alert severity="warning">{EmployeeMessages.managerCannotApprove}</Alert>
      )}
      <SaveButton
        label={EmployeeMessages.saveManager}
        isPending={save.isPending}
        onClick={() => {
          save.mutate();
        }}
      />
    </Stack>
  );
}
