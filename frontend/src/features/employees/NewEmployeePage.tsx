import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router';
import { CredentialDialog } from '@/features/employees/CredentialDialog';
import { PersonFields, RolePicker } from '@/features/employees/EmployeeFields';
import { listRoleOptions, type RoleOption } from '@/features/employees/employeesApi';
import { OfficeSelect } from '@/features/employees/OfficeSelect';
import { TeamSelect } from '@/features/employees/TeamSelect';
import { useEmployeeForm, type EmployeeFormState } from '@/features/employees/useEmployeeForm';
import { errorCodeOf } from '@/shared/api/ApiError';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ErrorCodes } from '@/shared/constants/errorCodes';
import { errorMessageFor, Messages } from '@/shared/constants/messages';

function Failure({ form }: { form: EmployeeFormState }): React.JSX.Element | null {
  const { error } = form.creation;
  if (error === null) return null;
  const code = errorCodeOf(error);
  if (code === ErrorCodes.EmailDuplicate) return null;
  return <Alert severity="error">{errorMessageFor(code)}</Alert>;
}

function Actions({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
      <Button component={Link} to={AppRoutes.Employees}>
        {Messages.cancel}
      </Button>
      <Button
        type="submit"
        variant="contained"
        disabled={!form.canCreate}
        loading={form.creation.isPending}
      >
        {EmployeeMessages.create}
      </Button>
    </Stack>
  );
}

function Details({ form }: { form: EmployeeFormState }): React.JSX.Element {
  return (
    <>
      <PersonFields form={form} />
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
    </>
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
    <Box component="form" noValidate onSubmit={submit} sx={{ display: 'grid', gap: 2 }}>
      <Failure form={form} />
      <Details form={form} />
      <RolePicker
        selected={form.values.roleIds}
        roles={roles}
        onChange={(roleIds) => {
          form.change({ roleIds });
        }}
      />
      <Alert severity="info">{EmployeeMessages.mustChange}</Alert>
      <Actions form={form} />
      {form.creation.data !== undefined && (
        <CredentialDialog
          credential={form.creation.data}
          onDone={() => void navigate(AppRoutes.Employees)}
        />
      )}
    </Box>
  );
}

export function NewEmployeePage(): React.JSX.Element {
  const roles = useQuery({ queryKey: ['role-options'], queryFn: listRoleOptions });
  if (roles.isError) return <LoadFailed onRetry={() => void roles.refetch()} />;
  if (roles.data === undefined) return <FullPageSpinner />;
  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        {EmployeeMessages.newEmployee}
      </Typography>
      <EmployeeForm roles={roles.data} />
    </Stack>
  );
}
