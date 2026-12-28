import { Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { RolePicker } from '@/features/employees/EmployeeFields';
import { listRoleOptions } from '@/features/employees/employeesApi';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

export function RoleField(props: {
  held: string[];
  selected: string[];
  onChange: (roleIds: string[]) => void;
}): React.JSX.Element {
  const roles = useQuery({ queryKey: ['role-options'], queryFn: listRoleOptions });
  return (
    <Stack spacing={2}>
      <RolePicker
        selected={props.selected}
        held={props.held}
        roles={roles.data ?? []}
        onChange={props.onChange}
      />
      <Typography variant="body2" color="text.secondary">
        {EmployeeMessages.roleChangeNote}
      </Typography>
    </Stack>
  );
}
