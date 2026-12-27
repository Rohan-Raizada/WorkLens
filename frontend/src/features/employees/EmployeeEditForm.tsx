import { Box, Button, Paper, Stack, TextField } from '@mui/material';
import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import {
  updateEmployee,
  type EmployeeChanges,
  type EmployeeDetail,
} from '@/features/employees/employeesApi';
import { OfficeSelect } from '@/features/employees/OfficeSelect';
import { SaveError } from '@/features/employees/SaveError';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { Messages } from '@/shared/constants/messages';
import { formCard } from '@/shared/theme/theme';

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
    officeId: person.officeId,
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
    <Paper
      variant="outlined"
      sx={{ ...formCard, display: 'grid', gap: 3 }}
      component="form"
      onSubmit={(event: React.SyntheticEvent) => {
        event.preventDefault();
        save.mutate();
      }}
    >
      {save.isError && <SaveError error={save.error} onReload={props.onReload} />}
      <Fields values={values} change={change} />
      <OfficeSelect
        value={values.officeId ?? ''}
        onChange={(officeId) => {
          change({ officeId: officeId === '' ? null : officeId });
        }}
      />
      <FormActions isPending={save.isPending} />
    </Paper>
  );
}
