import { Box, Button, Paper, Stack, TextField } from '@mui/material';
import { AssignmentSections } from '@/features/employees/AssignmentSections';
import type { EmployeeChanges, EmployeeDetail } from '@/features/employees/employeesApi';
import { OfficeSelect } from '@/features/employees/OfficeSelect';
import { SaveError } from '@/features/employees/SaveError';
import { useEmployeeEdit, type EmployeeEdit } from '@/features/employees/useEmployeeEdit';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { Messages } from '@/shared/constants/messages';
import { formCard } from '@/shared/theme/theme';
import { emailProblem, nameProblem } from '@/shared/validation';

interface FieldsProps {
  values: EmployeeChanges;
  change: (patch: Partial<EmployeeChanges>) => void;
}

const FIELDS = [
  { name: 'displayName', label: EmployeeMessages.name, type: 'text' },
  { name: 'email', label: EmployeeMessages.email, type: 'email' },
  { name: 'joiningDate', label: EmployeeMessages.joiningDate, type: 'date' },
] as const;

const problemIn = (values: EmployeeChanges, name: string): string | null => {
  if (name === 'displayName') return nameProblem(values.displayName);
  return name === 'email' ? emailProblem(values.email) : null;
};

function Fields({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <Box
      sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))' }}
    >
      {FIELDS.map(({ name, label, type }) => (
        <TextField
          error={problemIn(values, name) !== null}
          helperText={problemIn(values, name)}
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

function Details({ edit }: { edit: EmployeeEdit }): React.JSX.Element {
  return (
    <Paper variant="outlined" sx={{ ...formCard, display: 'grid', gap: 3 }}>
      <Fields values={edit.values} change={edit.change} />
      <OfficeSelect
        value={edit.values.officeId ?? ''}
        onChange={(officeId) => {
          edit.change({ officeId: officeId === '' ? null : officeId });
        }}
      />
    </Paper>
  );
}

function FormActions(props: { isPending: boolean; isInvalid: boolean }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ justifyContent: 'flex-end' }}>
      <Button href={AppRoutes.Employees}>{Messages.cancel}</Button>
      <Button
        type="submit"
        variant="contained"
        disabled={props.isInvalid}
        loading={props.isPending}
      >
        {EmployeeMessages.save}
      </Button>
    </Stack>
  );
}

export function EmployeeEditForm(props: {
  person: EmployeeDetail;
  isSelf: boolean;
  onReload: () => void;
}): React.JSX.Element {
  const edit = useEmployeeEdit(props.person);
  return (
    <Stack
      component="form"
      spacing={3}
      onSubmit={(event: React.SyntheticEvent) => {
        event.preventDefault();
        edit.save.mutate();
      }}
    >
      <Details edit={edit} />
      <AssignmentSections person={props.person} isSelf={props.isSelf} edit={edit} />
      {edit.save.isError && <SaveError error={edit.save.error} onReload={props.onReload} />}
      <FormActions
        isPending={edit.save.isPending}
        isInvalid={FIELDS.some(({ name }) => problemIn(edit.values, name) !== null)}
      />
    </Stack>
  );
}
