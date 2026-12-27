import {
  ArrowBack,
  PersonAddAlt1,
  PersonOutlined,
  ShieldOutlined,
  WorkOutlined,
} from '@mui/icons-material';
import { Alert, Box, Button, Divider, Paper, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router';
import { CredentialDialog } from '@/features/employees/CredentialDialog';
import { Field, fieldGrid, PersonFields, RolePicker } from '@/features/employees/EmployeeFields';
import { listRoleOptions, type RoleOption } from '@/features/employees/employeesApi';
import { OfficeSelect } from '@/features/employees/OfficeSelect';
import { TeamSelect } from '@/features/employees/TeamSelect';
import { useEmployeeForm, type EmployeeFormState } from '@/features/employees/useEmployeeForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { FormSection } from '@/shared/components/FormSection';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { softShadow } from '@/shared/theme/theme';

function Failure({ form }: { form: EmployeeFormState }): React.JSX.Element | null {
  const { error } = form.creation;
  if (error === null) return null;
  const code = errorCodeOf(error);
  if (code === ErrorCodes.EmailDuplicate) return null;
  return (
    <Alert severity="error" square>
      {errorMessageFor(code)}
    </Alert>
  );
}

function Actions({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <Stack
      direction={{ xs: 'column', sm: 'row' }}
      spacing={1}
      sx={{ p: 2, px: 3, alignItems: { sm: 'center' }, bgcolor: 'action.hover' }}
    >
      <Typography variant="body2" color="text.secondary" sx={{ flexGrow: 1 }}>
        {form.canCreate ? EmployeeMessages.mustChange : EmployeeMessages.stillNeeded}
      </Typography>
      <Button component={Link} to={AppRoutes.Employees}>
        {Messages.cancel}
      </Button>
      <Button
        type="submit"
        variant="contained"
        size="large"
        startIcon={<PersonAddAlt1 />}
        disabled={!form.canCreate}
        loading={form.creation.isPending}
      >
        {EmployeeMessages.create}
      </Button>
    </Stack>
  );
}

function Placement({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <Box sx={fieldGrid}>
      <Field form={form} name="joiningDate" label={EmployeeMessages.joiningDate} type="date" />
      <OfficeSelect
        value={form.values.officeId ?? ''}
        onChange={(officeId) => {
          form.change({ officeId: officeId === '' ? null : officeId });
        }}
      />
      <TeamSelect
        value={form.values.teamId ?? ''}
        onChange={(teamId) => {
          form.change({ teamId: teamId === '' ? null : teamId });
        }}
      />
    </Box>
  );
}

function Sections({
  form,
  roles,
}: {
  form: EmployeeFormState;
  roles: RoleOption[];
}): React.JSX.Element {
  const { sections } = EmployeeMessages;
  return (
    <Stack divider={<Divider />}>
      <FormSection icon={<PersonOutlined />} {...sections.person}>
        <PersonFields form={form} />
      </FormSection>
      <FormSection icon={<WorkOutlined />} {...sections.work}>
        <Placement form={form} />
      </FormSection>
      <FormSection icon={<ShieldOutlined />} {...sections.access}>
        <RolePicker
          selected={form.values.roleIds}
          roles={roles}
          onChange={(roleIds) => {
            form.change({ roleIds });
          }}
        />
      </FormSection>
    </Stack>
  );
}

function EmployeeForm({ roles }: { roles: RoleOption[] }): React.JSX.Element {
  const form = useEmployeeForm();
  const navigate = useNavigate();
  const submit = (event: React.SyntheticEvent): void => {
    event.preventDefault();
    form.creation.mutate();
  };
  return (
    <Paper
      component="form"
      noValidate
      onSubmit={submit}
      variant="outlined"
      sx={{ borderRadius: 3, overflow: 'hidden', boxShadow: softShadow }}
    >
      <Failure form={form} />
      <Sections form={form} roles={roles} />
      <Divider />
      <Actions form={form} />
      {form.creation.data !== undefined && (
        <CredentialDialog
          credential={form.creation.data}
          onDone={() => void navigate(AppRoutes.Employees)}
        />
      )}
    </Paper>
  );
}

function Heading(): React.JSX.Element {
  return (
    <Box>
      <Button component={Link} to={AppRoutes.Employees} startIcon={<ArrowBack />} size="small">
        {EmployeeMessages.title}
      </Button>
      <Typography variant="h4" component="h1">
        {EmployeeMessages.newEmployee}
      </Typography>
      <Typography color="text.secondary">{EmployeeMessages.newEmployeeDetail}</Typography>
    </Box>
  );
}

export function NewEmployeePage(): React.JSX.Element {
  const roles = useQuery({ queryKey: ['role-options'], queryFn: listRoleOptions });
  if (roles.isError) return <LoadFailed onRetry={() => void roles.refetch()} />;
  if (roles.data === undefined) return <FullPageSpinner />;
  return (
    <Stack spacing={3} sx={{ width: '100%', maxWidth: 960, mx: 'auto' }}>
      <Heading />
      <EmployeeForm roles={roles.data} />
    </Stack>
  );
}
