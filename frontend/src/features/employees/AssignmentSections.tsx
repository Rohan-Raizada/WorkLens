import { Alert, Divider, Stack, Typography } from '@mui/material';
import type { EmployeeDetail } from '@/features/employees/employeesApi';
import { ManagerForm } from '@/features/employees/ManagerForm';
import { RolesForm } from '@/features/employees/RolesForm';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

export function AssignmentSections(props: {
  person: EmployeeDetail;
  isSelf: boolean;
  onReload: () => void;
}): React.JSX.Element {
  const { person, onReload } = props;
  return (
    <Stack spacing={3}>
      <Divider />
      <Typography variant="h6" component="h2">
        {EmployeeMessages.rolesAndManager}
      </Typography>
      {props.isSelf ? (
        <Alert severity="info">{EmployeeMessages.ownRoles}</Alert>
      ) : (
        <RolesForm person={person} onReload={onReload} />
      )}
      <ManagerForm person={person} onReload={onReload} />
    </Stack>
  );
}
