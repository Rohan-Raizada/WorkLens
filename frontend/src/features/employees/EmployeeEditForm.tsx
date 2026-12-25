import { Alert, Box, Button, Stack, TextField } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import {
  updateEmployee,
  type EmployeeChanges,
  type EmployeeDetail,
} from '@/features/employees/employeesApi';
import { errorCodeOf } from '@/shared/api/ApiError';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

interface FieldsProps {
  values: EmployeeChanges;
  change: (patch: Partial<EmployeeChanges>) => void;
}

const FIELDS = [
  { name: 'displayName', label: EmployeeMessages.name, type: 'text' },
  { name: 'email', label: EmployeeMessages.email, type: 'email' },
  { name: 'joiningDate', label: EmployeeMessages.joiningDate, type: 'date' },
] as const;

function Fields({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))' }}
    >
      {FIELDS.map(({ name, label, type }) => (
        <TextField
          key={name}
          label={label}
          type={type}
          required
          value={values[name]}
          onChange={(event) => {
            change({ [name]: event.target.value });
          }}
        />
      ))}
    </Box>
  );
}

function SaveError({ error, onReload }: { error: Error; onReload: () => void }): React.JSX.Element {
  const code = errorCodeOf(error);
  const reload = code === ErrorCodes.ConcurrencyConflict && (
    <Button color="inherit" onClick={onReload}>
      {EmployeeMessages.reload}
    </Button>
  );
  return (
    <Alert severity="error" action={reload}>
      {errorMessageFor(code)}
    </Alert>
  );
}

interface Edit {
  values: EmployeeChanges;
  change: (patch: Partial<EmployeeChanges>) => void;
  save: UseMutationResult<void, Error, void>;
}

function useEdit(person: EmployeeDetail): Edit {
  const [values, setValues] = useState<EmployeeChanges>(() => ({
    displayName: person.displayName,
    email: person.email,
    joiningDate: person.joiningDate,
  }));
  const queries = useQueryClient();
  const navigate = useNavigate();
  const save = useMutation({
    mutationFn: async () => {
      await updateEmployee(person, values);
      await queries.invalidateQueries();
      await navigate(AppRoutes.Employees);
    },
  });
  const change = (patch: Partial<EmployeeChanges>): void => {
    setValues((current) => ({ ...current, ...patch }));
  };
  return { values, change, save };
}

function FormActions({ isPending }: { isPending: boolean }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ justifyContent: 'flex-end' }}>
      <Button href={AppRoutes.Employees}>{Messages.cancel}</Button>
      <Button type="submit" variant="contained" loading={isPending}>
        {EmployeeMessages.save}
      </Button>
    </Stack>
  );
}

export function EmployeeEditForm(props: {
  person: EmployeeDetail;
  onReload: () => void;
}): React.JSX.Element {
  const { values, change, save } = useEdit(props.person);
  return (
    <Stack
      component="form"
      spacing={3}
      onSubmit={(event: React.SyntheticEvent) => {
        event.preventDefault();
        save.mutate();
      }}
    >
      {save.isError && <SaveError error={save.error} onReload={props.onReload} />}
      <Fields values={values} change={change} />
      <FormActions isPending={save.isPending} />
    </Stack>
  );
}
