import { Alert, Divider, Stack, Typography } from '@mui/material';
import type { EmployeeDetail } from '@/features/employees/employeesApi';
import { ManagerField } from '@/features/employees/ManagerField';
import { RoleField } from '@/features/employees/RoleField';
import type { EmployeeEdit } from '@/features/employees/useEmployeeEdit';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

export function AssignmentSections(props: {
  person: EmployeeDetail;
  isSelf: boolean;
  edit: EmployeeEdit;
}): React.JSX.Element {
  const { person, edit } = props;
  return (
    <Stack spacing={3}>
      <Divider />
      <Typography variant="h6" component="h2">
        {EmployeeMessages.rolesAndManager}
      </Typography>
      {props.isSelf ? (
        <Alert severity="info">{EmployeeMessages.ownRoles}</Alert>
      ) : (
        <RoleField held={person.roleIds} selected={edit.roleIds} onChange={edit.chooseRole} />
      )}
      <ManagerField employeeId={person.id} value={edit.managerId} onChange={edit.chooseManager} />
    </Stack>
  );
}
