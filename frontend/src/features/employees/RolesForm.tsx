import { Stack, Typography } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { RolePicker } from '@/features/employees/EmployeeFields';
import { listRoleOptions, setRoles, type EmployeeDetail } from '@/features/employees/employeesApi';
import { SaveButton } from '@/features/employees/SaveButton';
import { SaveError } from '@/features/employees/SaveError';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';

export function RolesForm(props: {
  person: EmployeeDetail;
  onReload: () => void;
}): React.JSX.Element {
  const [selected, setSelected] = useState(props.person.roleIds);
  const roles = useQuery({ queryKey: ['role-options'], queryFn: listRoleOptions });
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: () => setRoles(props.person, selected),
    onSuccess: () => queries.invalidateQueries(),
  });
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      {save.isError && <SaveError error={save.error} onReload={props.onReload} />}
      <RolePicker selected={selected} roles={roles.data ?? []} onChange={setSelected} />
      <Typography variant="body2" color="text.secondary">
        {EmployeeMessages.roleChangeNote}
      </Typography>
      <SaveButton
        label={EmployeeMessages.saveRoles}
        isDisabled={selected.length === 0}
        isPending={save.isPending}
        onClick={() => {
          save.mutate();
        }}
      />
    </Stack>
  );
}
